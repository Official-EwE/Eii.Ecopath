' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Option Explicit On

Imports System.Configuration
Imports System.IO
Imports EwEUtils

''' <summary>
''' Settings class that uses a custom <see cref="SettingsProvider"/>.
''' </summary>
''' <remarks>
''' For details about the overridden settings behaviour refer to <see cref="cEwESettingsProvider"/>.
''' </remarks>
Partial Friend NotInheritable Class Settings

    ''' <summary>Custom <see cref="cEwESettingsProvider">settings provider</see>.</summary>
    Private m_provider As cEwESettingsProvider = Nothing

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Constructor.
    ''' </summary>
    ''' -----------------------------------------------------------------------
    Public Sub New()

        MyBase.New()

        Me.m_provider = New cEwESettingsProvider(Path.GetFileNameWithoutExtension(Application.ExecutablePath), Me)

    End Sub

    ''' <summary>Gets the saved CSV format, using regional settings for values not yet configured.</summary>
    Public Function GetCsvFormat() As cCsvFormat
        Dim regional As cCsvFormat = cCsvFormat.FromCurrentCulture()
        Return New cCsvFormat(If(String.IsNullOrEmpty(Me.CsvDelimiter), regional.Delimiter, Me.CsvDelimiter),
                              If(String.IsNullOrEmpty(Me.CsvDecimalPoint), regional.DecimalPoint, Me.CsvDecimalPoint))
    End Function

    ''' <summary>Read the installer-generated ID from user settings, or Nothing when no ID is stored.</summary>
    Public Function GetInstallationId() As Guid?
        If String.IsNullOrWhiteSpace(Me.InstallationId) Then
            Return Nothing
        End If

        Dim id As Guid = Guid.Parse(Me.InstallationId)
        If id = Guid.Empty Then
            Throw New InvalidDataException("The EwE installation ID must not be an empty GUID.")
        End If
        Return id
    End Function

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Get the default value for a given settings property name.
    ''' </summary>
    ''' <param name="strName">The name of the property to access. This name is not case-sensitive.</param>
    ''' <returns>A value, or Nothing if a property by this name does not exist.</returns>
    ''' -----------------------------------------------------------------------
    Public Function GetDefaultValue(strName As String) As Object
        Dim prop As SettingsProperty = Me.Properties(strName)
        If prop IsNot Nothing Then Return prop.DefaultValue
        Return Nothing
    End Function

End Class
