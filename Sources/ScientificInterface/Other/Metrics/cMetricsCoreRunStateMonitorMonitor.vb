Imports ScientificInterfaceShared

''' <summary>
''' Bwahaha
''' </summary>
Public Class cMetricsCoreRunStateMonitorMonitor

    Private ReadOnly Property Metrics As IUsageMetrics
    Private m_strLastComponent As String = ""

    Public Sub New(core As cCore, metrics As IUsageMetrics)
        Me.Metrics = metrics
        AddHandler core.StateMonitor.CoreExecutionStateEvent, AddressOf Me.OnCoreExecutionStateEvent
    End Sub

    Private Sub OnCoreExecutionStateEvent(sm As cCoreStateMonitor)
        If (sm.IsBusy) Then
            If (String.IsNullOrEmpty(Me.m_strLastComponent)) Then
                ' This is nasssssty
                If sm.IsEcopathRunning Then Me.m_strLastComponent = "Ecopath"
                If sm.IsEcosimRunning Then Me.m_strLastComponent = "Ecosim"
                If sm.IsEcospaceRunning Then Me.m_strLastComponent = "Ecospace"
                If sm.IsSearching Then
                    Me.m_strLastComponent = sm.SearchMode.ToString
                End If

                Debug.Assert(Not String.IsNullOrEmpty(Me.m_strLastComponent))

                Me.Metrics.RunStarted(Me.m_strLastComponent)
            End If
        Else
            If (Not String.IsNullOrEmpty(Me.m_strLastComponent)) Then
                Me.Metrics.RunEnded(Me.m_strLastComponent)
                Me.m_strLastComponent = ""
            End If
        End If

    End Sub
End Class
