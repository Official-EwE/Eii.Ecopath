' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports System.IO
Imports EwECore.Database
Imports EwEUtils.NetUtilities
Imports EwEUtils.SystemUtilities

Namespace DataSources

    ''' =======================================================================
    ''' <summary>
    ''' Factory for creating data sources
    ''' </summary>
    ''' =======================================================================
    Public Class cDataSourceFactory

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Returns an EwE <see cref="eDataSourceTypes">datasource type</see> that
        ''' will be able to interact with the provided file name.
        ''' </summary>
        ''' <param name="strFile">Name of the file.</param>
        ''' <returns>A <see cref="eDataSourceTypes">datasource type</see>
        ''' indicating what type of EwE datasource will be able to interact with
        ''' the provided file name.</returns>
        ''' -------------------------------------------------------------------
        Public Shared Function GetSupportedType(strFile As String) As eDataSourceTypes

            Select Case Path.GetExtension(strFile).ToLower

                Case ".eii"
                    Return eDataSourceTypes.EII

                Case ".accdb", ".eweaccdb"
                    ' check if alongside this file there is a .ewesqlite file
                    Dim dir As String = Path.GetDirectoryName(strFile)
                    Dim baseName As String = Path.GetFileNameWithoutExtension(strFile)

                    Dim sqliteFile As String = Path.Combine(dir, baseName & ".ewesqlite")
                    ' Check if sqlite file is present,
                    '   but also check if WebSocket server is running, needed for Access-Sqlite data source comparison,
                    '   otherwise it will be a waist of resources
                    If File.Exists(sqliteFile) Then             ' Rik disabled And cWebsocketHelper.IsRunning() Then
                        Return eDataSourceTypes.AccessVsSqlite
                    End If

                    Return eDataSourceTypes.Access2007

                Case ".mdb", ".ewemdb"
                    If cSystemUtils.Is64BitProcess() Then
                        Return eDataSourceTypes.Access2007
                    Else
                        Return eDataSourceTypes.Access2003
                    End If
                Case ".sqlite", ".ewesqlite"
                    Return eDataSourceTypes.Sqlite
                Case ".eiixml"
                    Return eDataSourceTypes.EIIXML

            End Select

            ' Explore URL protocols
            Dim i As Integer = strFile.IndexOf(":"c)

            ' Is probably a URL protocol?
            If (i > 0) Then
                Select Case strFile.Substring(0, i)
                    Case "ewe-ecobase"
                        Return eDataSourceTypes.EcoBase
                End Select
            End If

            Return eDataSourceTypes.NotSet

        End Function

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Returns the default extension for a given <see cref="eDataSourceTypes">datasource type</see>.
        ''' </summary>
        ''' <param name="dst">The <see cref="eDataSourceTypes">datasource type</see> to query.</param>
        ''' <returns>A string providing a file extension, or an empty string if
        ''' the given datasource type is not supported.</returns>
        ''' -------------------------------------------------------------------
        Public Shared Function GetDefaultExtension(dst As eDataSourceTypes) As String
            Select Case dst
                Case eDataSourceTypes.Access2003 : Return ".ewemdb"
                Case eDataSourceTypes.EII : Return ".eii"
                Case eDataSourceTypes.Access2007, eDataSourceTypes.AccessVsSqlite : Return ".eweaccdb"
                Case eDataSourceTypes.EIIXML : Return ".eiixml"
            End Select
            Return ""
        End Function

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Returns the compatibility of a given database with the current code.
        ''' </summary>
        ''' <param name="strDatabase"></param>
        ''' <param name="access">Flag that must state whether the database can be accessed.</param>
        ''' <param name="strDetectionPath">Receives a short, stable tag identifying which
        ''' INTERNAL route this call took to reach its verdict - not just the verdict
        ''' itself. Added specifically because "TooOld" (for instance) can be reached
        ''' three genuinely different ways here (the x86 helper's version-check
        ''' succeeding, that same helper failing and falling back to a conservative
        ''' block, or a normal direct Open()/Compatibility() call finding a real
        ''' too-old version) - each exercises different code and is worth testing
        ''' separately, even though they're indistinguishable from the caller's own
        ''' "comp" value alone. One of: "Jet3x64-confirmed", "Jet3x64-unconfirmed",
        ''' "DirectOpen", "EII", "EIIXML", "EcoBase", "NotSet".</param>
        ''' <returns></returns>
        ''' <remarks></remarks>
        ''' -------------------------------------------------------------------
        Public Shared Function GetCompatibility(strDatabase As String, ByRef access As eDatasourceAccessType) As cEwEDatabase.eCompatibilityTypes
            Dim detectionPath As String = ""
            Return cDataSourceFactory.GetCompatibility(strDatabase, access, detectionPath)
        End Function
        Public Shared Function GetCompatibility(strDatabase As String, ByRef access As eDatasourceAccessType, ByRef strDetectionPath As String) As cEwEDatabase.eCompatibilityTypes

            Dim comp As cEwEDatabase.eCompatibilityTypes = cEwEDatabase.eCompatibilityTypes.Unknown
            Dim dst As eDataSourceTypes = cDataSourceFactory.GetSupportedType(strDatabase)
            strDetectionPath = ""

            ' Detect file type
            Select Case dst
                Case eDataSourceTypes.Access2007, eDataSourceTypes.Access2003, eDataSourceTypes.AccessVsSqlite

                    If File.Exists(strDatabase) Then

                        ' A genuine legacy Jet3 (pre-Access-2000) file can be
                        ' identified directly from its own file header, with
                        ' no connection attempt at all - which matters on a
                        ' 64-bit process, where ACE is the only available
                        ' OLEDB provider (there is no 64-bit build of the
                        ' classic Jet provider) and cannot reliably open a
                        ' true Jet3 file. Without this pre-check, db.Open()
                        ' below would fail before db.Compatibility ever got
                        ' a chance to run, masking a real pre-EwE6 Ecopath 5
                        ' database behind a generic access-failure message
                        ' instead of correctly reporting TooOld - exactly
                        ' what already happens correctly on 32-bit, where
                        ' the classic provider opens the file fine and
                        ' db.Compatibility reaches TooOld by reading the
                        ' actual Ecopath 5 version stored inside it.
                        If cEwEAccessDatabase.IsLegacyJetFormat(strDatabase) AndAlso cSystemUtils.Is64BitProcess() Then

                            ' Confirmed Jet3, on a 64-bit process - ACE
                            ' cannot open this at all. A genuinely 32-bit
                            ' process never reaches this branch (see the
                            ' AndAlso above): on 32-bit the classic Jet
                            ' provider opens a Jet3 file directly, so the
                            ' Else branch below already handles it
                            ' correctly, the same way it always has.
                            '
                            ' Jet3 alone doesn't mean TooOld specifically -
                            ' it could equally be Importable (an
                            ' old-but-still-convertible Ecopath 5 file).
                            ' Get the REAL version number from a spawned
                            ' x86 helper process (EwEImportHelper.exe),
                            ' which uses the classic Jet provider directly
                            ' - the one data-access layer proven, in this
                            ' project, to actually open a Jet3 file.
                            Dim sVersion As Single = 0.0!
                            If cEwEAccessDatabase.TryGetLegacyVersionViaX86Helper(strDatabase, sVersion) Then
                                comp = cEwEDatabase.CompatibilityFromVersion(sVersion, New cEwEAccessDatabase().MaxDBVersion())
                                strDetectionPath = "Jet3x64-confirmed"
                            Else
                                ' Helper missing, timed out, or failed for
                                ' some other reason - no real version
                                ' number to go on, so fall back to the
                                ' conservative default: block rather than
                                ' risk silently misclassifying a file we
                                ' genuinely can't verify as safe.
                                comp = cEwEDatabase.eCompatibilityTypes.TooOld
                                strDetectionPath = "Jet3x64-unconfirmed"
                            End If
                            access = eDatasourceAccessType.Failed_UnknownType

                        Else
                            ' Covers both "not Jet3 at all" and "Jet3, but
                            ' on a genuinely 32-bit process" - the classic
                            ' Jet provider opens a true Jet3 file directly
                            ' there, no helper needed, same as it always
                            ' has.
                            Dim db As New cEwEAccessDatabase()
                            access = db.Open(strDatabase)
                            If (access = eDatasourceAccessType.Opened) Then
                                comp = db.Compatibility
                                db.Close()
                            End If
                            strDetectionPath = "DirectOpen"
                        End If
                    Else
                        access = eDatasourceAccessType.Failed_FileNotFound
                    End If

                Case eDataSourceTypes.EII, eDataSourceTypes.EIIXML

                    If File.Exists(strDatabase) Then
                        comp = cEwEDatabase.eCompatibilityTypes.EwE6
                        access = eDatasourceAccessType.Opened
                    Else
                        access = eDatasourceAccessType.Failed_FileNotFound
                    End If
                    strDetectionPath = dst.ToString()

                Case eDataSourceTypes.EcoBase

                    If cSystemUtils.IsConnectedToInternet("https://ecobase.ecopath.org") Then
                        comp = cEwEDatabase.eCompatibilityTypes.Importable
                        access = eDatasourceAccessType.Success
                    Else
                        ' ToDo: create explicit enum value Failed_NoInternet
                        access = eDatasourceAccessType.Failed_FileNotFound
                    End If
                    strDetectionPath = "EcoBase"

                Case eDataSourceTypes.Sqlite
                    Dim db As New cEwEEFDatabase()
                    access = db.Open(strDatabase)
                    If (access = eDatasourceAccessType.Opened) Then
                        comp = db.Compatibility
                        db.Close()
                    End If
                    strDetectionPath = "Sqlite"

                Case eDataSourceTypes.NotSet

                    comp = cEwEDatabase.eCompatibilityTypes.Unknown
                    access = eDatasourceAccessType.Failed_Unknown
                    strDetectionPath = "NotSet"

            End Select

            Return comp

        End Function

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Create a data source onto an existing <see cref="cEwEDatabase">EwE database</see>.
        ''' </summary>
        ''' <param name="db"><see cref="cEwEDatabase">cEwEDatabase</see> to create a datasource for.</param>
        ''' <param name="ds">The newly created datasource.</param>
        ''' <returns>A <see cref="eStatusFlags">Status flag</see> that indicates the valid</returns>
        ''' -------------------------------------------------------------------
        Public Shared Function Create(ByRef db As cEwEDatabase, ByRef ds As IEwEDataSource) As eStatusFlags

            Dim nResult As eStatusFlags = eStatusFlags.OK

            If TypeOf db Is cEwEAccessDatabase Then
                ' Create a DB datasource on a MS Access database
                ds = New cDBDataSource(db)
            End If
            Return nResult

        End Function

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Create a data source for a given <see cref="eDataSourceTypes">type of EwE datasource</see>.
        ''' </summary>
        ''' <param name="dst"><see cref="eDataSourceTypes">Type of EwE datasource</see> to create.</param>
        ''' <returns>A <see cref="IEwEDataSource">IEwEDataSource</see> or 
        ''' Nothing if creation failed</returns>
        ''' -------------------------------------------------------------------
        Public Shared Function Create(dst As eDataSourceTypes) As IEwEDataSource

            Dim nResult As eStatusFlags = eStatusFlags.OK

            Select Case dst

                Case eDataSourceTypes.EII
                    Return New cEIIDataSource()

                Case eDataSourceTypes.EIIXML
                    Return New cEIIXMLDataSource()

                Case eDataSourceTypes.Access2003,
                     eDataSourceTypes.Access2007
                    ' Create a DB datasource on a MS Access database
                    Return New cDBDataSource(New cEwEAccessDatabase())
                Case eDataSourceTypes.AccessVsSqlite
                    Return New cDBDataSource(New cEwEVersusDatabase(New cEwEAccessDatabase(), New cEwEEFDatabase()))

                Case eDataSourceTypes.Sqlite
                    Return New cDBDataSource(New cEwEEFDatabase())
                Case Else
                    '
            End Select

            'Failure
            Return Nothing

        End Function

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Create a data source for a given file name.
        ''' </summary>
        ''' <param name="strFileName">The file to create the data source for.</param>
        ''' <returns>A <see cref="IEwEDataSource">IEwEDataSource</see> or 
        ''' Nothing if creation failed</returns>
        ''' <remarks>The factory will attempt to decipher from the file name
        ''' which <see cref="eDataSourceTypes">type of EwE datasource</see>
        ''' is requred.</remarks>
        ''' -------------------------------------------------------------------
        Public Shared Function Create(strFileName As String) As IEwEDataSource

            Return Create(GetSupportedType(strFileName))

        End Function

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' States whether the operating system supports a given type of EwE 
        ''' <see cref="eDataSourceTypes">data source</see>.
        ''' </summary>
        ''' <param name="dst">The type of EwE <see cref="eDataSourceTypes">data source</see>
        ''' to test.</param>
        ''' <returns>True if the system appears to support the given type of
        ''' data source. The check is implemented by the actual data sources. 
        ''' Implementations can range from simple file checks to online driver 
        ''' validations.</returns>
        ''' -------------------------------------------------------------------
        Public Shared Function IsOSSupported(dst As eDataSourceTypes) As Boolean

            Dim ds As IEwEDataSource = cDataSourceFactory.Create(dst)
            If ds Is Nothing Then Return False
            Return ds.IsOSSupported(dst)

        End Function

    End Class

End Namespace ' DataSources
