' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports System.Text.RegularExpressions

Namespace Logging

    Public NotInheritable Class DiagnosticUserSanatizor

        Private ReadOnly m_pattern As Regex

        Public Sub New(userName As String)
            Dim profilePath As String = "(?<prefix>(?:[A-Za-z]:)?[\\/]+(?:Users|Documents and Settings|home)[\\/]+)(?<profile>[^\\/""<>|:\r\n]+)"
            Dim pattern As String = profilePath
            If Not String.IsNullOrWhiteSpace(userName) Then
                pattern &= "|" & Regex.Escape(userName)
            End If
            m_pattern = New Regex(pattern, RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant,
                                  TimeSpan.FromSeconds(1))
        End Sub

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
