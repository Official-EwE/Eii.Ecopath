Imports EwEUtils.Logging
Imports Serilog.Events
Imports Serilog.Parsing

''' <summary>
''' A sanitizer to remove personal information from Serilog events.
''' </summary>
Public NotInheritable Class LogEventSanitizer

    Private ReadOnly m_sanitizer As DiagnosticUserSanitizer

    ''' <summary>
    ''' Constructor
    ''' </summary>
    ''' <param name="username">The username to sanitize from log events.</param>
    Public Sub New(username As String)
        ' ToDo: Perhaps change this for a list of sanitizers
        Me.m_sanitizer = New DiagnosticUserSanitizer(username)
    End Sub

    ''' <summary>
    ''' Creates a sanitized copy of a log event.
    ''' </summary>
    Public Function Sanitize(logEvent As LogEvent) As LogEvent

        Dim properties As New List(Of LogEventProperty)

        For Each item As KeyValuePair(Of String, LogEventPropertyValue) In logEvent.Properties
            properties.Add(New LogEventProperty(item.Key, SanitizeValue(item.Value)))
        Next

        ' Preserve exception information as sanitized text.
        If logEvent.Exception IsNot Nothing Then
            properties.Add(New LogEventProperty("DiagnosticException", New ScalarValue(Me.m_sanitizer.Sanitize(logEvent.Exception.ToString()))))
        End If

        ' Sanitize the message template, preserving its structure.
        Dim template As MessageTemplate = SanitizeTemplate(logEvent.MessageTemplate)

        Return New LogEvent(logEvent.Timestamp, logEvent.Level, Nothing, template, properties,
            logEvent.TraceId.GetValueOrDefault(), logEvent.SpanId.GetValueOrDefault())

    End Function

    ''' <summary>
    ''' Recursively sanitizes a structured log event value
    ''' </summary>
    Private Function SanitizeValue(value As LogEventPropertyValue) As LogEventPropertyValue

        If TypeOf value Is ScalarValue Then

            Dim scalar As Object = DirectCast(value, ScalarValue).Value

            ' Only sanitize string values, preserving other scalar types
            If TypeOf scalar Is String Then
                Return New ScalarValue(Me.m_sanitizer.Sanitize(DirectCast(scalar, String)))
            End If

            Return value

        ElseIf TypeOf value Is SequenceValue Then

            Dim elements As New List(Of LogEventPropertyValue)

            For Each item As LogEventPropertyValue In DirectCast(value, SequenceValue).Elements
                elements.Add(SanitizeValue(item))
            Next

            Return New SequenceValue(elements)

        ElseIf TypeOf value Is StructureValue Then

            Dim str As StructureValue = DirectCast(value, StructureValue)
            Dim properties As New List(Of LogEventProperty)

            For Each item As LogEventProperty In str.Properties
                properties.Add(New LogEventProperty(item.Name, SanitizeValue(item.Value)))
            Next

            Return New StructureValue(properties, str.TypeTag)

        ElseIf TypeOf value Is DictionaryValue Then

            Dim dic As DictionaryValue = DirectCast(value, DictionaryValue)
            Dim entries As New List(Of KeyValuePair(Of ScalarValue, LogEventPropertyValue))

            For Each item As KeyValuePair(Of ScalarValue, LogEventPropertyValue) In dic.Elements
                Dim key As ScalarValue = DirectCast(SanitizeValue(item.Key), ScalarValue)
                entries.Add(New KeyValuePair(Of ScalarValue, LogEventPropertyValue)(key, SanitizeValue(item.Value)))
            Next

            Return New DictionaryValue(entries)

        End If

        Throw New InvalidOperationException("Unsupported log event property value.")

    End Function

    ''' <summary>
    ''' Sanitizes a message template, preserving its structure.
    ''' </summary>
    ''' <param name="template">The template to sanitize.</param>
    Private Function SanitizeTemplate(template As MessageTemplate) As MessageTemplate

        Dim tokens As New List(Of MessageTemplateToken)
        Dim changed As Boolean = False

        For Each token As MessageTemplateToken In template.Tokens

            If TypeOf token Is TextToken Then

                Dim original As String = DirectCast(token, TextToken).Text
                Dim sanitized As String = Me.m_sanitizer.Sanitize(original)

                If Not Object.ReferenceEquals(original, sanitized) Then
                    tokens.Add(New TextToken(sanitized))
                    changed = True
                    Continue For
                End If

            End If

            tokens.Add(token)

        Next

        If Not changed Then Return template

        Return New MessageTemplate(tokens)

    End Function

End Class