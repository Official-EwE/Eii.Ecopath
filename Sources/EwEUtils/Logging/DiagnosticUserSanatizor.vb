' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports System.Text.RegularExpressions

Namespace Logging

    ''' <summary>Replaces user names and profile-directory names in diagnostic text with the &lt;user&gt; placeholder.</summary>
    Public NotInheritable Class DiagnosticUserSanatizor

        Private ReadOnly m_pattern As Regex

        ''' <summary>Creates a sanitizer that also replaces occurrences of the specified user name.</summary>
        ''' <param name="userName">User name to redact; null or whitespace disables name matching.</param>
        Public Sub New(userName As String)
            Dim profilePath As String = "(?<prefix>(?:[A-Za-z]:)?[\\/]+(?:Users|Documents and Settings|home)[\\/]+)(?<profile>[^\\/""<>|:\r\n]+)"
            Dim pattern As String = profilePath
            If Not String.IsNullOrWhiteSpace(userName) Then
                pattern &= "|" & Regex.Escape(userName)
            End If
            m_pattern = New Regex(pattern, RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant,
                                  TimeSpan.FromSeconds(1))
        End Sub

        ''' <summary>Redacts matching user names and profile-directory names; returns Nothing for a Nothing input.</summary>
        ''' <param name="value">Diagnostic text to sanitize.</param>
        ''' <returns>The sanitized text, or Nothing when <paramref name="value"/> is Nothing.</returns>
        Public Function Sanatize(value As String) As String
            If value Is Nothing Then Return Nothing
            Return m_pattern.Replace(value, Function(match)
                                                If match.Groups("profile").Success Then
                                                    Return match.Groups("prefix").Value & "<user>"
                                                End If
                                                Return "<user>"
                                            End Function)
        End Function

    End Class

End Namespace
