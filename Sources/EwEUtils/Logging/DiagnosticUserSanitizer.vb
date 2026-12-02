' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports System.IO
Imports System.Text

Namespace Logging

    ''' <summary>
    ''' Replaces user names and profile-directory names in diagnostic text with sanitized placeholders.
    ''' </summary>
    Public NotInheritable Class DiagnosticUserSanitizer

        Private ReadOnly m_replacements As New List(Of KeyValuePair(Of String, String))

        Public Sub New(username As String)

            Me.Add(Path.GetTempPath(), "<temp>")
            Me.Add(Environment.SpecialFolder.ApplicationData, "<appdata>")
            Me.Add(Environment.SpecialFolder.LocalApplicationData, "<localappdata>")
            Me.Add(Environment.SpecialFolder.MyDocuments, "<documents>")
            Me.Add(Environment.SpecialFolder.DesktopDirectory, "<desktop>")
            Me.Add(Environment.SpecialFolder.UserProfile, "<userprofile>")

            ' Process the most specific (=longest) matches first
            Me.m_replacements.Sort(Function(a, b) b.Key.Length.CompareTo(a.Key.Length))

            ' Last but not least
            Me.Add(username, "<user>")

        End Sub

        Private Sub Add(folder As Environment.SpecialFolder, replacement As String)
            Me.Add(Environment.GetFolderPath(folder), replacement)
        End Sub

        Private Sub Add(value As String, replacement As String)

            If String.IsNullOrWhiteSpace(value) Then Return

            value = value.TrimEnd("\"c, "/"c)

            If value.Length = 0 Then Return

            For Each item As KeyValuePair(Of String, String) In Me.m_replacements
                If String.Equals(item.Key, value, StringComparison.OrdinalIgnoreCase) Then Return
            Next
            Me.m_replacements.Add(New KeyValuePair(Of String, String)(value, replacement))

        End Sub

        Public Function Sanitize(value As String) As String

            If String.IsNullOrEmpty(value) Then Return value

            For Each item In Me.m_replacements
                value = ReplaceOrdinalIgnoreCase(value, item.Key, item.Value)
            Next

            Return value

        End Function

        Private Shared Function ReplaceOrdinalIgnoreCase(value As String, search As String, replacement As String) As String

            Dim index As Integer = value.IndexOf(search, StringComparison.OrdinalIgnoreCase)

            ' No match: return the original string without allocating.
            If index < 0 Then Return value

            Dim result As New StringBuilder(value.Length)
            Dim offset As Integer = 0

            While index >= 0
                result.Append(value, offset, index - offset)
                result.Append(replacement)

                offset = index + search.Length
                index = value.IndexOf(search, offset, StringComparison.OrdinalIgnoreCase)
            End While

            result.Append(value, offset, value.Length - offset)

            Return result.ToString()

        End Function

    End Class

End Namespace
