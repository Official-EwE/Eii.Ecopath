Imports ScientificInterfaceShared

''' <summary>
''' An implementation of <see cref="IUsageMetrics"/>, to be interconnected with Grafana.
''' </summary>
''' <remarks>
''' This class is used when metrics reporting is disabled, or when the application is running
''' in a development environment.
''' </remarks>
Public Class cUsageMetrics
    Implements IUsageMetrics

    Private m_id As String = ""
    Private m_version As String = ""

    Private Const EVENT_CATEGORY_APPLICATION As String = "Application"
    Private Const EVENT_CATEGORY_UI As String = "UI"
    Private Const EVENT_CATEGORY_EXECUTION As String = "Execution"

    Private Const EVENT_SESSION_STARTED As String = "Session started"
    Private Const EVENT_SESSION_ENDED As String = "Session ended"
    Private Const EVENT_FORM_ACTIVATED As String = "Form activated"
    Private Const EVENT_FORM_DEACTIVATED As String = "Form deactivated"
    Private Const EVENT_RUN_STARTED As String = "Run started"
    Private Const EVENT_RUN_ENDED As String = "Run ended"

    Private m_monitor As cMetricsCoreRunStateMonitorMonitor = Nothing

    Public Sub New()
        Dim id As Guid? = EwE6ApplicationFramework.InstallationId
        Me.m_id = If(id.HasValue, id.GetValueOrDefault().ToString("D"), String.Empty)
        Me.m_version = EwE6ApplicationFramework.Version(True, True)
    End Sub

    Public Sub Monitor(core As cCore) Implements IUsageMetrics.Monitor
        If (Me.m_monitor IsNot Nothing) Then Return
        Me.m_monitor = New cMetricsCoreRunStateMonitorMonitor(core, Me)
    End Sub

    Public Sub ApplicationStart() Implements IUsageMetrics.ApplicationStart
        SendMetricsEvent(EVENT_CATEGORY_APPLICATION, EVENT_SESSION_STARTED)
    End Sub

    Public Sub ApplicationEnd() Implements IUsageMetrics.ApplicationEnd
        SendMetricsEvent(EVENT_CATEGORY_APPLICATION, EVENT_SESSION_ENDED)
    End Sub

    Public Sub FormActivated(identifier As String, runstate As eCoreExecutionState) Implements IUsageMetrics.FormActivated
        SendMetricsEvent(EVENT_CATEGORY_UI, EVENT_FORM_ACTIVATED, identifier)
    End Sub

    Public Sub FormDeactivated(identifier As String, runstate As eCoreExecutionState) Implements IUsageMetrics.FormDeactivated
        SendMetricsEvent(EVENT_CATEGORY_UI, EVENT_FORM_DEACTIVATED, identifier)
    End Sub

    Public Sub RunStarted(identifier As String) Implements IUsageMetrics.RunStarted
        SendMetricsEvent(EVENT_CATEGORY_EXECUTION, EVENT_RUN_STARTED, identifier)
    End Sub

    Public Sub RunEnded(identifier As String) Implements IUsageMetrics.RunEnded
        SendMetricsEvent(EVENT_CATEGORY_EXECUTION, EVENT_RUN_ENDED, identifier)
    End Sub

    Private Sub SendMetricsEvent(category As String, eventName As String, Optional identifier As String = "", Optional runstate As eCoreExecutionState = eCoreExecutionState.Idle)

        If My.Settings.SendAnonymousDiagnostics = False Then Return

        Try
            ' ToDo: send this into the nether and beyond
            Console.WriteLine("Metrics stub: {0}: {1}; {2}; {3}; [{4}; {5}]", Me.m_id, Me.m_version, category, eventName, identifier, runstate)
        Catch ex As Exception
            ' ToDo: log this exception
        End Try

    End Sub

End Class
