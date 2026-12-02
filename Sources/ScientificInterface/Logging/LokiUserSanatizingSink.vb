' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports EwEUtils.Logging
Imports Serilog.Core
Imports Serilog.Events
Imports Serilog.Parsing

''' <summary>Sanitizes diagnostic log events before forwarding them to the Loki logger.</summary>
Friend NotInheritable Class LokiUserSanatizingSink
    Implements ILogEventSink, IDisposable

    Private ReadOnly m_logger As Serilog.Core.Logger
    Private ReadOnly m_sanatizor As DiagnosticUserSanatizor
    Private ReadOnly m_template As MessageTemplate = New MessageTemplateParser().Parse("{DiagnosticMessage:l}{DiagnosticException:l}")

    ''' <summary>Creates a sink that sanitizes diagnostic events before writing them to the logger.</summary>
    ''' <param name="logger">Logger that receives sanitized events.</param>
    ''' <param name="userName">User name to redact from diagnostic data.</param>
    Public Sub New(logger As Serilog.Core.Logger, userName As String)
        m_logger = logger
        m_sanatizor = New DiagnosticUserSanatizor(userName)
    End Sub

    ''' <summary>Sanitizes the event's properties, rendered message, and exception text before forwarding it.</summary>
    ''' <param name="logEvent">Log event to sanitize and forward.</param>
    Public Sub Emit(logEvent As LogEvent) Implements ILogEventSink.Emit
        Try
            Dim properties As New List(Of LogEventProperty)
            For Each item In logEvent.Properties
                Dim name As String = m_sanatizor.Sanatize(item.Key)
                If name <> "DiagnosticMessage" AndAlso name <> "DiagnosticException" Then
                    properties.Add(New LogEventProperty(name, SanatizeValue(item.Value)))
                End If
            Next
            properties.Add(New LogEventProperty("DiagnosticMessage", New ScalarValue(m_sanatizor.Sanatize(logEvent.RenderMessage()))))
            Dim exceptionText As String = If(logEvent.Exception Is Nothing, "", Environment.NewLine & logEvent.Exception.ToString())
            properties.Add(New LogEventProperty("DiagnosticException", New ScalarValue(m_sanatizor.Sanatize(exceptionText))))
            m_logger.Write(New LogEvent(logEvent.Timestamp, logEvent.Level, Nothing, m_template, properties))
        Catch ex As Exception
            ' Never forward the original event if rendering or sanitization fails.
            System.Diagnostics.Trace.TraceError("Loki diagnostic sanitization failed: {0}", ex)
        End Try
    End Sub

    Private Function SanatizeValue(value As LogEventPropertyValue) As LogEventPropertyValue
        If TypeOf value Is ScalarValue Then
            Dim scalar As Object = DirectCast(value, ScalarValue).Value
            If scalar Is Nothing Then Return New ScalarValue(Nothing)
            If TypeOf scalar Is String OrElse Type.GetTypeCode(scalar.GetType()) = TypeCode.Object Then
                Return New ScalarValue(m_sanatizor.Sanatize(Convert.ToString(scalar, Globalization.CultureInfo.InvariantCulture)))
            End If
            Return value
        End If
        If TypeOf value Is SequenceValue Then
            Return New SequenceValue(DirectCast(value, SequenceValue).Elements.Select(Function(item) SanatizeValue(item)))
        End If
        If TypeOf value Is StructureValue Then
            Dim structuredValue = DirectCast(value, StructureValue)
            Return New StructureValue(structuredValue.Properties.Select(Function(item) New LogEventProperty(m_sanatizor.Sanatize(item.Name), SanatizeValue(item.Value))),
                                      m_sanatizor.Sanatize(structuredValue.TypeTag))
        End If
        If TypeOf value Is DictionaryValue Then
            Dim entries = DirectCast(value, DictionaryValue).Elements.Select(
                Function(item) New KeyValuePair(Of ScalarValue, LogEventPropertyValue)(DirectCast(SanatizeValue(item.Key), ScalarValue), SanatizeValue(item.Value)))
            Return New DictionaryValue(entries)
        End If
        Throw New InvalidOperationException("Unsupported log event property value.")
    End Function

    ''' <summary>Disposes the wrapped Loki logger.</summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        m_logger.Dispose()
    End Sub
End Class
