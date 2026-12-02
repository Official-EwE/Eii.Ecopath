' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports Serilog
Imports Serilog.Core
Imports Serilog.Events

''' <summary>
''' Sanitizes log events before forwarding them to another logger.
''' </summary>
Friend NotInheritable Class SanitizingSink
    Implements ILogEventSink

    Private ReadOnly m_logger As ILogger
    Private ReadOnly m_sanitizer As LogEventSanitizer

    Public Sub New(logger As ILogger, sanitizer As LogEventSanitizer)
        Me.m_logger = logger
        Me.m_sanitizer = sanitizer
    End Sub

    Public Sub Emit(logEvent As LogEvent) Implements ILogEventSink.Emit

        Dim sanitized As LogEvent

        Try
            sanitized = Me.m_sanitizer.Sanitize(logEvent)
        Catch ex As Exception

            ' Never forward an event that could not be sanitized.
            System.Diagnostics.Trace.TraceError("Diagnostic sanitization failed.")
            Return

        End Try

        Me.m_logger.Write(sanitized)

    End Sub

End Class
