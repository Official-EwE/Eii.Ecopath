' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).

Namespace Other

    ''' <summary>Options for grid CSV import and export.</summary>
    Public Class ucOptionsCsv
        Inherits UserControl
        Implements IOptionsPage

        Private ReadOnly m_delimiter As New TextBox()
        Private ReadOnly m_decimalPoint As New TextBox()

        Public Property UIContext As cUIContext Implements IUIElement.UIContext
        Public Event OnChanged(sender As IOptionsPage, args As EventArgs) Implements IOptionsPage.OnChanged

        Public Sub New(uic As cUIContext)
            Me.UIContext = uic
            Me.AutoScaleMode = AutoScaleMode.Dpi

            Dim title As New cEwEHeaderLabel With {
                .Text = My.Resources.ResourceManager.GetString("OPTIONS_PAGE_CSV"),
                .Dock = DockStyle.Top
            }
            Dim layout As New TableLayoutPanel With {
                .Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 2, .RowCount = 2,
                .Padding = New Padding(8)
            }
            layout.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            layout.Controls.Add(New Label With {.Text = My.Resources.ResourceManager.GetString("OPTIONS_CSV_DELIMITER"), .AutoSize = True, .Anchor = AnchorStyles.Left}, 0, 0)
            layout.Controls.Add(m_delimiter, 1, 0)
            layout.Controls.Add(New Label With {.Text = My.Resources.ResourceManager.GetString("OPTIONS_CSV_DECIMAL_POINT"), .AutoSize = True, .Anchor = AnchorStyles.Left}, 0, 1)
            layout.Controls.Add(m_decimalPoint, 1, 1)
            Me.Controls.Add(layout)
            Me.Controls.Add(title)

            Dim regional As cCsvFormat = cCsvFormat.FromCurrentCulture()
            m_delimiter.Text = If(String.IsNullOrEmpty(My.Settings.CsvDelimiter), regional.Delimiter, My.Settings.CsvDelimiter)
            m_decimalPoint.Text = If(String.IsNullOrEmpty(My.Settings.CsvDecimalPoint), regional.DecimalPoint, My.Settings.CsvDecimalPoint)
        End Sub

        Public Function CanApply() As Boolean Implements IOptionsPage.CanApply
            Try
                Dim format As New cCsvFormat(m_delimiter.Text, m_decimalPoint.Text)
                Return True
            Catch ex As ArgumentException
                Return False
            End Try
        End Function

        Public Function Apply() As IOptionsPage.eApplyResultType Implements IOptionsPage.Apply
            If Not CanApply() Then
                MessageBox.Show(Me, My.Resources.ResourceManager.GetString("OPTIONS_CSV_INVALID"),
                                My.Resources.ResourceManager.GetString("OPTIONS_PAGE_CSV"), MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return IOptionsPage.eApplyResultType.Failed
            End If
            My.Settings.CsvDelimiter = m_delimiter.Text
            My.Settings.CsvDecimalPoint = m_decimalPoint.Text
            Return IOptionsPage.eApplyResultType.Success
        End Function

        Public Sub SetDefaults() Implements IOptionsPage.SetDefaults
            Dim regional As cCsvFormat = cCsvFormat.FromCurrentCulture()
            m_delimiter.Text = regional.Delimiter
            m_decimalPoint.Text = regional.DecimalPoint
        End Sub

        Public Function CanSetDefaults() As Boolean Implements IOptionsPage.CanSetDefaults
            Return True
        End Function
    End Class
End Namespace
