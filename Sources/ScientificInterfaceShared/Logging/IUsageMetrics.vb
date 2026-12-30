' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

''' <summary>
''' Interface for EwE usage metrics.
''' </summary>
''' <remarks>
''' This interface is used to report usage metrics to the EwE development team. Logging are
''' reported anonymously and are used to improve the user experience of EwE.
''' </remarks>
Public Interface IUsageMetrics

    ''' <summary>
    ''' Monitor the specified <see cref="cCore">core</see> for execution state changes.
    ''' </summary>
    ''' <param name="core">The core to monitor.</param>
    Sub Monitor(core As cCore)

    ''' <summary>
    ''' Report that the application has started.
    ''' </summary>
    Sub ApplicationStart()

    ''' <summary>
    ''' Report that the application has ended.
    ''' </summary>
    Sub ApplicationEnd()

    ''' <summary>
    ''' Report that a form has been activated.
    ''' </summary>
    ''' <param name="identifier">The form identifier.</param>
    ''' <param name="runstate">The execution state of the form.</param>
    Sub FormActivated(identifier As String, runstate As eCoreExecutionState)

    ''' <summary>
    ''' Report that a form has been deactivated.
    ''' </summary>
    ''' <param name="identifier">The form identifier.</param>
    ''' <param name="runstate">The execution state of the form.</param> 
    Sub FormDeactivated(identifier As String, runstate As eCoreExecutionState)

    ''' <summary>
    ''' Report that a run has started.
    ''' </summary>
    ''' <param name="identifier">The run identifier.</param>
    Sub RunStarted(identifier As String)

    ''' <summary>
    ''' Report that a run has ended.
    ''' </summary>
    ''' <param name="identifier">The run identifier.</param>
    Sub RunEnded(identifier As String)

End Interface
