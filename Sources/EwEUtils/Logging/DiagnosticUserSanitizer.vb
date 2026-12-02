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

            Dim result As StringBuilder = Nothing
            Dim offset As Integer = 0

            While offset < value.Length

                Dim matchIndex As Integer = -1
                Dim matchLength As Integer = 0
                Dim replacement As String = Nothing

                ' Find the next occurrence of any sensitive value.
                For Each item As KeyValuePair(Of String, String) In Me.m_replacements

                    Dim index As Integer = value.IndexOf(
                item.Key, offset, StringComparison.OrdinalIgnoreCase)

                    If index < 0 Then Continue For

                    ' Prefer the earliest match, or the longest match
                    ' when multiple matches start at the same position.
                    If matchIndex < 0 OrElse
                index < matchIndex OrElse
                (index = matchIndex AndAlso item.Key.Length > matchLength) Then

                        matchIndex = index
                        matchLength = item.Key.Length
                        replacement = item.Value

                    End If

                Next

                ' No more matches.
                If matchIndex < 0 Then Exit While

                ' Allocate only when a replacement is necessary.
                If result Is Nothing Then result = New StringBuilder(value.Length)

                result.Append(value, offset, matchIndex - offset)
                result.Append(replacement)

                offset = matchIndex + matchLength

            End While

            ' Return the original string if nothing was replaced.
            If result Is Nothing Then Return value

            result.Append(value, offset, value.Length - offset)

            Return result.ToString()

        End Function

    End Class

End Namespace
