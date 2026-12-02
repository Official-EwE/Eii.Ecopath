' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports Microsoft.Extensions.Logging
Imports ScientificInterfaceShared
Imports Debug = System.Diagnostics.Debug

''' <summary>
''' An implementation of <see cref="IUsageMetrics"/>, to be interconnected with Grafana.
''' </summary>
''' <remarks>
''' This class is used when metrics reporting is disabled, or when the application is running
''' in a development environment.
''' </remarks>
Public Class cUsageMetrics
    Implements IUsageMetrics

    Private m_installationID As String = ""
    Private m_sessionID As String = ""
    Private m_version As String = ""
    Private m_logger As ILogger = Nothing

    Private Const EVENT_CATEGORY_APPLICATION As String = "Application"
    Private Const EVENT_CATEGORY_UI As String = "UI"
    Private Const EVENT_CATEGORY_EXECUTION As String = "Execution"

    Private Const EVENT_SESSION_STARTED As String = "SessionStarted"
    Private Const EVENT_SESSION_ENDED As String = "SessionEnded"
    Private Const EVENT_FORM_ACTIVATED As String = "FormActivated"
    Private Const EVENT_FORM_DEACTIVATED As String = "FormDeactivated"
    Private Const EVENT_RUN_STARTED As String = "RunStarted"
    Private Const EVENT_RUN_ENDED As String = "RunEnded"

    Private m_monitor As cMetricsCoreRunStateMonitorMonitor = Nothing

    Public Sub New(logger As ILogger)
        Me.m_logger = logger

        Me.m_sessionID = EwE6ApplicationFramework.SessionId.ToString("D")

        Dim installationID As Guid? = EwE6ApplicationFramework.InstallationId
        Me.m_installationID = If(installationID.HasValue, installationID.GetValueOrDefault().ToString("D"), String.Empty)

        Me.m_version = EwE6ApplicationFramework.Version(True, True)
    End Sub

    Public Sub Monitor(core As cCore) Implements IUsageMetrics.Monitor
        If (Me.m_monitor IsNot Nothing) Then Return
        Me.m_monitor = New cMetricsCoreRunStateMonitorMonitor(core, Me)
    End Sub

    Public Sub ApplicationStart() Implements IUsageMetrics.ApplicationStart
        SendMetricsEvent(EVENT_CATEGORY_APPLICATION, EVENT_SESSION_STARTED, "", eCoreExecutionState.Idle)
    End Sub

    Public Sub ApplicationEnd() Implements IUsageMetrics.ApplicationEnd
        SendMetricsEvent(EVENT_CATEGORY_APPLICATION, EVENT_SESSION_ENDED, "", eCoreExecutionState.Idle)
    End Sub

    Public Sub FormActivated(identifier As String, runstate As eCoreExecutionState) Implements IUsageMetrics.FormActivated
        SendMetricsEvent(EVENT_CATEGORY_UI, EVENT_FORM_ACTIVATED, identifier, runstate)
    End Sub

    Public Sub FormDeactivated(identifier As String, runstate As eCoreExecutionState) Implements IUsageMetrics.FormDeactivated
        SendMetricsEvent(EVENT_CATEGORY_UI, EVENT_FORM_DEACTIVATED, identifier, runstate)
    End Sub

    Public Sub RunStarted(identifier As String) Implements IUsageMetrics.RunStarted
        SendMetricsEvent(EVENT_CATEGORY_EXECUTION, EVENT_RUN_STARTED, identifier, eCoreExecutionState.Idle)
    End Sub

    Public Sub RunEnded(identifier As String) Implements IUsageMetrics.RunEnded
        SendMetricsEvent(EVENT_CATEGORY_EXECUTION, EVENT_RUN_ENDED, identifier, eCoreExecutionState.Idle)
    End Sub

    Private Sub SendMetricsEvent(category As String, eventName As String, identifier As String, runstate As eCoreExecutionState)

        If Not My.Settings.SendAnonymousDiagnostics Then Return

        Try
            Me.m_logger.LogInformation(
                "Usage event {EventName}: category {Category}; " &
                "identifier {Identifier}; runstate {RunState}; " &
                "session {SessionID}; installationID {InstallationID};" &
                "version {Version}; (UsageEvent={UsageEvent})",
                eventName,
                category,
                identifier,
                runstate.ToString(),
                Me.m_sessionID,
                Me.m_installationID,
                Me.m_version,
                True)
        Catch ex As Exception
            Debug.WriteLine("Failed to report usage event: " & ex.Message)
        End Try

    End Sub

End Class
