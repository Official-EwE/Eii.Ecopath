' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports System.IO
Imports System.Reflection
Imports EwECore.Database
Imports EwELicense
Imports EwEUtils.Logging
Imports EwEUtils.SystemUtilities
Imports EwEUtils.Utilities
Imports Microsoft.Extensions.Logging
Imports ScientificInterfaceShared
Imports Serilog
Imports Serilog.Sinks.Grafana.Loki
Imports SharedResources = ScientificInterfaceShared.My.Resources

#Const DEBUG_LOGGING = True

Module EwE6ApplicationFramework

#Region " Private vars "

    Private m_splash As frmSplash = Nothing
    Private m_main As frmEwE6 = Nothing
    Private m_root As String = ""

    Private m_pluginfolders() As String = New String() {"", ".\plugins"}
    Private m_lsa As New Dictionary(Of String, Assembly)

    Private m_bExpirationChecked As Boolean = False
    Private m_logger As Microsoft.Extensions.Logging.ILogger = Nothing
    Private m_lokiLogger As Serilog.Core.Logger

    Private m_metrics As IUsageMetrics = Nothing

    Private ReadOnly m_installationId As New Lazy(Of Guid?)(Function() My.Settings.GetInstallationId())
    Private ReadOnly m_sessionID As Guid = Guid.NewGuid()

#End Region ' Private vars 

    Public ReadOnly Property InstallationId As Guid?
        Get
            Return m_installationId.Value
        End Get
    End Property

    Public ReadOnly Property SessionId As Guid
        Get
            Return m_sessionID
        End Get
    End Property

    Public Sub Main()

        ConfigureLogging()

        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf OnUnhandledException

        Try
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException, False)
            RunApplication()

        Catch ex As Exception
            Log.Fatal(ex, "An unhandled exception caused the application to terminate.")
            Throw

        Finally
            RemoveHandler AppDomain.CurrentDomain.UnhandledException, AddressOf OnUnhandledException
            ShutdownLogging()

        End Try

    End Sub

    Private Sub OnUnhandledException(sender As Object, args As UnhandledExceptionEventArgs)
        Try
            Log.Fatal(TryCast(args.ExceptionObject, Exception),
                "An unhandled exception occurred. IsTerminating: {IsTerminating}. ExceptionObject: {ExceptionObject}",
                args.IsTerminating, args.ExceptionObject)
        Finally
            Log.CloseAndFlush()
        End Try
    End Sub

    Private Sub RunApplication()

        ' Initialize LoggerFactory
        LoggingContext.LoggerFactory = LoggerFactory.Create(Sub(builder)
                                                                builder.AddSerilog()
                                                            End Sub)

        ' Initialize logger after LoggerFactory is created
        m_logger = LoggingContext.LoggerFactory.CreateLogger("EwE6ApplicationFramework")

        ' Initaize usage metrics logging
        m_metrics = New UsageLogging(m_logger)

        AddHandler AppDomain.CurrentDomain.AssemblyResolve, AddressOf OnResolveAssembly

        ' Opt in to EwECore's local-working-copy staging (OneDrive/cloud-
        ' sync save-safety) for THIS interactive application specifically.
        ' Off by default in EwECore.dll itself, since it's also used by
        ' non-interactive consumers (e.g. EwERunConsole, via cCoreService)
        ' that never call Save() and would only pay staging's cost for no
        ' possible benefit. See cEwEDatabase.EnableLocalStaging's own doc
        ' comment.
        cEwEDatabase.EnableLocalStaging = True

        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)

        m_root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)

        ' Launch Splash window in separate thread
        ' https://stackoverflow.com/questions/32418695/show-splash-screen-during-loading-the-main-form
        If (My.Settings.ShowSplash) Then
            m_splash = New frmSplash()
            Dim threadSplashStart As New Threading.ThreadStart(AddressOf Splash)
            Dim threadSplash As New Threading.Thread(threadSplashStart)
            threadSplash.SetApartmentState(Threading.ApartmentState.STA)
            threadSplash.Start()
        End If

        ' Define new main UI
        m_main = New frmEwE6()

        AddHandler m_main.OnLoadCompleted, AddressOf OnLoadCompleted
        m_logger.LogInformation($"EwE6ApplicationFramework.Main() - Starting application version {Version(True, True)}")
        Application.Run(m_main)
        RemoveHandler m_main.OnLoadCompleted, AddressOf OnLoadCompleted
        RemoveHandler AppDomain.CurrentDomain.AssemblyResolve, AddressOf OnResolveAssembly

        cFileUtils.PurgeTempFiles()

        ' Termninate well
        My.Settings.Save()

    End Sub

#Region " Release mode "

    Public ReadOnly Property ReleaseMode As eReleaseMode
        Get
#If BETA = 1 Then
            Return eReleaseMode.Beta
#End If
#If DEBUG Then
            Return eReleaseMode.Dev
#Else
            Return eReleaseMode.Release
#End If
        End Get
    End Property

#End Region ' Release mode

#Region " Localization "

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Find resource satellite assemblies in the known locations (not the GAK) 
    ''' </summary>
    ''' <param name="sender"></param>
    ''' <param name="args"></param>
    ''' <returns></returns>
    ''' -----------------------------------------------------------------------
    Private Function OnResolveAssembly(sender As Object, args As ResolveEventArgs) As Assembly

        Dim an As New AssemblyName(args.Name)
        Dim ass As Assembly = Nothing

        If (Not an.Name.EndsWith(".resources")) Then Return ass

        ' Not sure if sat ass is loaded more than once. I presume not, but does not hurt to check
        Dim key As String = an.Name & "_" & an.CultureInfo.Name
        If m_lsa.ContainsKey(key) Then
            Return m_lsa(key)
        End If

        ' Find in possible locations
        Dim fn As String = LocateResourceAssembly(m_root, an)
        Dim i As Integer = 0
        While (i < m_pluginfolders.Count - 1) And String.IsNullOrEmpty(fn)
            fn = LocateResourceAssembly(Path.Combine(m_root, m_pluginfolders(i)), an)
            i += 1
        End While

        If Not String.IsNullOrWhiteSpace(fn) Then
            Try
                ass = Assembly.LoadFile(fn)
            Catch ex As Exception
                m_logger.LogError(ex, "OnResolveAssemlby(" & key & ")")
            End Try
        End If
        m_lsa(key) = ass

        Return ass

    End Function

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' 
    ''' </summary>
    ''' <param name="folder"></param>
    ''' <param name="an"></param>
    ''' <returns></returns>
    ''' -----------------------------------------------------------------------
    Private Function LocateResourceAssembly(folder As String, an As AssemblyName) As String
        Dim fn As String = Path.Combine(folder, an.CultureInfo.Name, an.Name + ".dll")
        If (File.Exists(fn)) Then Return fn
        Return ""
    End Function

#End Region ' Localization

#Region " Splash screen "

    Private Sub Splash()
        Application.Run(m_splash)
    End Sub

    Private Sub OnLoadCompleted(sender As Object, args As EventArgs)
        CloseSplash()
        m_main.Activate()
    End Sub

    Public Sub CloseSplash()
        If (m_splash Is Nothing) Then Return
        If (m_splash.Disposing) Or (m_splash.IsDisposed) Then Return
        m_splash.Invoke(New MethodInvoker(AddressOf m_splash.Close))
        m_splash.Dispose()
        m_splash = Nothing
    End Sub

    ''' <summary>
    ''' Send a status message to the splash window
    ''' </summary>
    ''' <param name="message">The message.</param>
    Public Sub SplashStatus(message As String)
        Throw New NotImplementedException("So sorry")
    End Sub

#End Region ' Splash screen

#Region " Version formatting "

    Public Function EwEVersion(bIncludeCompileDate As Boolean, bIncludeBitness As Boolean, bIncludeRelease As Boolean) As String

        Dim strCaption As String = cStringUtils.Localize(SharedResources.GENERIC_LABEL_DOUBLE, My.Resources.GENERIC_CAPTION, Version(bIncludeCompileDate, bIncludeBitness))
        If bIncludeRelease Then
            Dim strRelease As String = EwERelease()
            If (Not String.IsNullOrEmpty(strRelease)) Then
                strCaption = cStringUtils.Localize(SharedResources.GENERIC_LABEL_DETAILED, strCaption, strRelease)
            End If
        End If
        Return strCaption

    End Function

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Get the EwE6.exe release version, formatted as a string.
    ''' </summary>
    ''' <remarks>
    ''' The release version is taken from the informational version, which CI stamps
    ''' with the GitVersion release number (e.g. "6.7.109") and which matches the file
    ''' version. The assembly version is deliberately fixed for strong-name binding and
    ''' is therefore not suitable for display.
    ''' </remarks>
    ''' <param name="bIncludeBitness">Inlcude 32 or 64 bitness in version string.</param>
    ''' <param name="bIncludeCompilationDate">Inlcude compilation date in version string.</param>
    ''' -----------------------------------------------------------------------
    Public ReadOnly Property Version(Optional bIncludeCompilationDate As Boolean = False, Optional bIncludeBitness As Boolean = False) As String
        Get
            Try
                Dim ass As Assembly = Assembly.GetAssembly(GetType(EwE6ApplicationFramework))
                Dim an As AssemblyName = ass.GetName()
                Dim strVersion As String = cAssemblyUtils.GetInformationalVersion(an)

                ' Strip source revision suffix appended by SDK builds ("6.7.109+abcdef")
                Dim plusIndex As Integer = strVersion.IndexOf("+"c)
                If plusIndex > 0 Then
                    strVersion = strVersion.Substring(0, plusIndex)
                End If

                If bIncludeCompilationDate Then
                    strVersion = cStringUtils.Localize(SharedResources.VERSION_EXT_COMPILED, strVersion, cAssemblyUtils.GetCompileDate(an).ToShortDateString)
                End If

                If bIncludeBitness Then
                    strVersion = cStringUtils.Localize("{0} - {1}", strVersion, If(cSystemUtils.Is64BitProcess, SharedResources.BITNESS_64, SharedResources.BITNESS_32))
                End If

                Return strVersion
            Catch ex As Exception
                m_logger.LogError(ex, "Version")
                Return ""
            End Try
        End Get
    End Property

    ''' <summary>
    ''' Returns the release mode of EwE: beta, debug, official release
    ''' </summary>
    ''' <returns></returns>
    Public Function EwERelease() As String

        Dim strRelease As String = ""
        Select Case EwE6ApplicationFramework.ReleaseMode
            Case eReleaseMode.Beta
                strRelease = My.Resources.VERSION_BETA
            Case eReleaseMode.Dev
                strRelease = My.Resources.VERSION_DEVELOPMENT
            Case eReleaseMode.Release
                ' NOP
        End Select

#If DEBUG Then
        If Not String.IsNullOrWhiteSpace(strRelease) Then
            strRelease &= ", "
        End If
        strRelease += "DEBUG " & AppContext.BaseDirectory
#End If
        Return strRelease

    End Function

    ''' <summary>
    ''' Returns the registration status of EwE
    ''' </summary>
    ''' <returns></returns>
    Public Function EwERegistration(lic As cLicense) As String

        Try
            If (lic IsNot Nothing) Then
                If (lic.IsRegistered) Then
                    'If (lic.IsLicensed) Then
                    Return cStringUtils.Localize(My.Resources.REGISTRATION_ACTIVE, lic.Owner, cDateUtils.ToShortDateStringFullYear(lic.Expiry))
                    'Else
                    '    Return cStringUtils.Localize(My.Resources.REGISTRATION_EXPIRED, lic.Owner)
                    'End If
                End If
            End If
        Catch ex2 As ObjectDisposedException
            ' Can happen during app shutdown. Ignore
        Catch ex As Exception

        End Try
        Return My.Resources.REGISTRATION_NONE

    End Function

    ''' <summary>
    ''' Returns the license of EwE: Pro [teams|individual], free version
    ''' </summary>
    Public Function EwELicense(lic As cLicense) As String
        Try
            If (lic IsNot Nothing) Then
                If (lic.IsRegistered) Then
                    Select Case lic.LicenseType
                        Case cLicense.eLicenseType.NotSet
                            Return My.Resources.LICENSE_PRO
                        Case cLicense.eLicenseType.Team
                            Return My.Resources.LICENSE_PRO_TEAM
                        Case cLicense.eLicenseType.Individual
                            Return My.Resources.LICENSE_PRO_INDIVIDUAL
                    End Select
                End If
            End If
        Catch ex2 As ObjectDisposedException
            ' Can happen during app shutdown. Ignore
        Catch ex As Exception

        End Try
        Return My.Resources.LICENSE_FREE
    End Function

#End Region ' Version formatting


#Region " Logging "

    Private Sub ConfigureLogging()

        Dim configuration As New LoggerConfiguration()

        configuration.MinimumLevel.Debug()
        configuration.Enrich.WithThreadId()
        configuration.Enrich.WithThreadName()

        ConfigureLocalLogging(configuration)
        ConfigureRemoteLogging(configuration)

        Log.Logger = configuration.CreateLogger()

    End Sub

    Private Sub ConfigureLocalLogging(configuration As LoggerConfiguration)

        Dim logPath As String = Path.GetDirectoryName(LoggingContext.LogFile)
        Dim outputTemplate As String = "[{Timestamp:HH:mm:ss} {Level:u3} Tid:{ThreadId}]({ThreadName}) {Message:lj}{NewLine}{Exception}"

        configuration.WriteTo.File(
            Path.Combine(logPath, "log-.txt"),
            outputTemplate:=outputTemplate,
            rollingInterval:=RollingInterval.Day)

    End Sub

    Private Sub ConfigureRemoteLogging(configuration As LoggerConfiguration)

        ' Do not transmit diagnostics if Grafana is not configured.
        If String.IsNullOrEmpty(My.Settings.GrafanaLokiToken) Then Return

#If DEBUG And Not DEBUG_LOGGING Then
        ' Do not transmit diagnostics from debug builds
        Return
#End If

        Dim appVersion As String = Version(False, False)

#If Not DEBUG_LOGGING Then
        ' Do not transmit diagnostics from locally build versions of EwE
        If String.Equals(appVersion, "1.0.0", StringComparison.Ordinal) Then Return
#End If

        Dim credentials As New LokiCredentials With {
            .Login = "ewe",
            .Password = My.Settings.GrafanaLokiToken
        }

        ' No need to localize remote logs, they are for diagnostics only.
        Dim labels As LokiLabel() = {
            New LokiLabel With {.Key = "app", .Value = "EwE"},
            New LokiLabel With {.Key = "env", .Value = "test"},
            New LokiLabel With {.Key = "version", .Value = appVersion},
            New LokiLabel With {.Key = "bit", .Value = If(cSystemUtils.Is64BitProcess, "64bit", "32bit")}}

        Dim installationId As String = If(
            EwE6ApplicationFramework.InstallationId.HasValue,
            EwE6ApplicationFramework.InstallationId.GetValueOrDefault().ToString("D"),
            String.Empty)

        Dim sessionId As String = EwE6ApplicationFramework.SessionId.ToString("D")

        ' Configure the remote logger.
        Dim remoteConfiguration As New LoggerConfiguration()

        remoteConfiguration.MinimumLevel.Information()
        remoteConfiguration.Enrich.WithProperty("InstallationId", installationId)
        remoteConfiguration.Enrich.WithProperty("SessionId", sessionId)

        remoteConfiguration.WriteTo.GrafanaLoki("https://logs.ecopath.org", credentials:=credentials, labels:=labels)

        m_lokiLogger = remoteConfiguration.CreateLogger()

        ConfigureRemoteForwarding(configuration, m_lokiLogger, New LogEventSanitizer(Environment.UserName),
                                  Function() My.Settings.SendAnonymousDiagnostics)

    End Sub

    Friend Sub ConfigureRemoteForwarding(configuration As LoggerConfiguration, remoteLogger As Serilog.ILogger,
                                         sanitizer As LogEventSanitizer, diagnosticsEnabled As Func(Of Boolean))

        Dim sanitizingSink As New SanitizingSink(remoteLogger, sanitizer)
        configuration.WriteTo.Conditional(
            Function(logEvent)
                If Not diagnosticsEnabled() Then Return False
                If logEvent.Level >= Serilog.Events.LogEventLevel.Error Then Return True

                Dim usageValue As Serilog.Events.LogEventPropertyValue = Nothing
                Return logEvent.Level >= Serilog.Events.LogEventLevel.Information AndAlso
                    logEvent.Properties.TryGetValue("UsageEvent", usageValue) AndAlso
                    TypeOf usageValue Is Serilog.Events.ScalarValue AndAlso
                    Object.Equals(DirectCast(usageValue, Serilog.Events.ScalarValue).Value, True)
            End Function,
            Sub(sink) sink.Sink(sanitizingSink, restrictedToMinimumLevel:=Serilog.Events.LogEventLevel.Information))

    End Sub

    Private Sub ShutdownLogging()

        Try
            Log.CloseAndFlush()
        Finally
            If m_lokiLogger IsNot Nothing Then
                m_lokiLogger.Dispose()
                m_lokiLogger = Nothing
            End If
        End Try

    End Sub

#End Region ' Logging

#Region " Metrics"
    Public ReadOnly Property Metrics As IUsageMetrics
        Get
            Return m_metrics
        End Get
    End Property

#End Region ' Logging

End Module
