' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).

Imports System.Globalization

Namespace Controls.EwEGrid

    ''' <summary>Delimiter and decimal separator used for grid CSV files.</summary>
    Public NotInheritable Class cCsvFormat
        Public Sub New(delimiter As String, decimalPoint As String)
            If String.IsNullOrEmpty(delimiter) OrElse delimiter.IndexOfAny(New Char() {""""c, ControlChars.Cr, ControlChars.Lf}) >= 0 Then
                Throw New ArgumentException("The delimiter must not be empty or contain a quote or line break.", NameOf(delimiter))
            End If
            If String.IsNullOrEmpty(decimalPoint) OrElse decimalPoint.IndexOfAny("0123456789+-eE".ToCharArray()) >= 0 OrElse
               decimalPoint.Any(Function(ch) Char.IsWhiteSpace(ch) OrElse Char.IsControl(ch)) Then
                Throw New ArgumentException("The decimal point must not be empty or contain digits, signs, exponent letters, or whitespace.", NameOf(decimalPoint))
            End If
            Me.Delimiter = delimiter
            Me.DecimalPoint = decimalPoint
        End Sub

        Public ReadOnly Property Delimiter As String
        Public ReadOnly Property DecimalPoint As String

        ''' <summary>Creates a format from the current user's regional settings.</summary>
        Public Shared Function FromCurrentCulture() As cCsvFormat
            Dim culture As CultureInfo = CultureInfo.CurrentCulture
            Return New cCsvFormat(culture.TextInfo.ListSeparator, culture.NumberFormat.NumberDecimalSeparator)
        End Function

        Friend Function CreateNumberFormat() As NumberFormatInfo
            Dim format As NumberFormatInfo = DirectCast(CultureInfo.InvariantCulture.NumberFormat.Clone(), NumberFormatInfo)
            format.NumberDecimalSeparator = Me.DecimalPoint
            Return format
        End Function
    End Class
End Namespace
