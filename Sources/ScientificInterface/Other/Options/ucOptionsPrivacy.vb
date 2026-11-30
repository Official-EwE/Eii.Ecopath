' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991 Ecopath International Initiative (EII)

Imports SharedResources = ScientificInterfaceShared.My.Resources

Namespace Other

    Public Class ucOptionsPrivacy
        Inherits UserControl
        Implements IOptionsPage

        Private m_hdrName As cEwEHeaderLabel
        Private m_tlpPrivacy As TableLayoutPanel
        Private m_lblInfo As Label
        Private m_lblInstalllationID As Label
        Private m_tlpID As TableLayoutPanel
        Private WithEvents m_btnCopy As Button
        Private WithEvents m_cbSendDiagnostics As CheckBox
        Private WithEvents m_cbSendMetrics As CheckBox
        Private m_tbxInstallationID As TextBox

        Public Property UIContext As cUIContext Implements IUIElement.UIContext

        Public Sub New(uic As cUIContext)
            Me.UIContext = uic
            Me.InitializeComponent()
        End Sub

        Public Event OnChanged(sender As IOptionsPage, args As EventArgs) Implements IOptionsPage.OnChanged

        Public Function CanApply() As Boolean Implements IOptionsPage.CanApply
            Return True
        End Function

        Public Function Apply() As IOptionsPage.eApplyResultType Implements IOptionsPage.Apply
            My.Settings.SendAnonymousDiagnostics = Me.m_cbSendDiagnostics.Checked
            My.Settings.SendAnonymousMetrics = Me.m_cbSendMetrics.Checked
            Return IOptionsPage.eApplyResultType.Success
        End Function

        Public Sub SetDefaults() Implements IOptionsPage.SetDefaults
            Me.m_cbSendDiagnostics.Checked = CBool(My.Settings.GetDefaultValue("SendAnonymousDiagnostics"))
            Me.m_cbSendMetrics.Checked = CBool(My.Settings.GetDefaultValue("SendAnonymousMetrics"))
        End Sub

        Public Function CanSetDefaults() As Boolean Implements IOptionsPage.CanSetDefaults
            Return True
        End Function

        Protected Overrides Sub OnLoad(e As EventArgs)
            MyBase.OnLoad(e)

            Dim id As Guid? = EwE6ApplicationFramework.InstallationId
            m_tbxInstallationID.Text = If(id.HasValue, id.GetValueOrDefault().ToString("D"), String.Empty)
            Me.m_cbSendDiagnostics.Checked = My.Settings.SendAnonymousDiagnostics

            Me.m_btnCopy.Image = SharedResources.CopyHS
        End Sub

        Private Sub InitializeComponent()
            Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(ucOptionsPrivacy))
            Me.m_hdrName = New ScientificInterfaceShared.Controls.cEwEHeaderLabel()
            Me.m_tlpPrivacy = New System.Windows.Forms.TableLayoutPanel()
            Me.m_lblInfo = New System.Windows.Forms.Label()
            Me.m_cbSendDiagnostics = New System.Windows.Forms.CheckBox()
            Me.m_lblInstalllationID = New System.Windows.Forms.Label()
            Me.m_tlpID = New System.Windows.Forms.TableLayoutPanel()
            Me.m_btnCopy = New System.Windows.Forms.Button()
            Me.m_tbxInstallationID = New System.Windows.Forms.TextBox()
            Me.m_cbSendMetrics = New System.Windows.Forms.CheckBox()
            Me.m_tlpPrivacy.SuspendLayout()
            Me.m_tlpID.SuspendLayout()
            Me.SuspendLayout()
            '
            'm_hdrName
            '
            Me.m_hdrName.CanCollapseParent = False
            Me.m_hdrName.CollapsedParentHeight = 0
            resources.ApplyResources(Me.m_hdrName, "m_hdrName")
            Me.m_hdrName.IsCollapsed = False
            Me.m_hdrName.Name = "m_hdrName"
            '
            'm_tlpPrivacy
            '
            resources.ApplyResources(Me.m_tlpPrivacy, "m_tlpPrivacy")
            Me.m_tlpPrivacy.Controls.Add(Me.m_lblInfo, 0, 0)
            Me.m_tlpPrivacy.Controls.Add(Me.m_cbSendDiagnostics, 0, 1)
            Me.m_tlpPrivacy.Controls.Add(Me.m_lblInstalllationID, 0, 3)
            Me.m_tlpPrivacy.Controls.Add(Me.m_tlpID, 0, 4)
            Me.m_tlpPrivacy.Controls.Add(Me.m_cbSendMetrics, 0, 2)
            Me.m_tlpPrivacy.Name = "m_tlpPrivacy"
            '
            'm_lblInfo
            '
            resources.ApplyResources(Me.m_lblInfo, "m_lblInfo")
            Me.m_lblInfo.Name = "m_lblInfo"
            '
            'm_cbSendDiagnostics
            '
            resources.ApplyResources(Me.m_cbSendDiagnostics, "m_cbSendDiagnostics")
            Me.m_cbSendDiagnostics.Name = "m_cbSendDiagnostics"
            Me.m_cbSendDiagnostics.UseVisualStyleBackColor = True
            '
            'm_lblInstalllationID
            '
            resources.ApplyResources(Me.m_lblInstalllationID, "m_lblInstalllationID")
            Me.m_lblInstalllationID.Name = "m_lblInstalllationID"
            '
            'm_tlpID
            '
            resources.ApplyResources(Me.m_tlpID, "m_tlpID")
            Me.m_tlpID.Controls.Add(Me.m_btnCopy, 1, 0)
            Me.m_tlpID.Controls.Add(Me.m_tbxInstallationID, 0, 0)
            Me.m_tlpID.Name = "m_tlpID"
            '
            'm_btnCopy
            '
            resources.ApplyResources(Me.m_btnCopy, "m_btnCopy")
            Me.m_btnCopy.Name = "m_btnCopy"
            Me.m_btnCopy.UseVisualStyleBackColor = True
            '
            'm_tbxInstallationID
            '
            resources.ApplyResources(Me.m_tbxInstallationID, "m_tbxInstallationID")
            Me.m_tbxInstallationID.Name = "m_tbxInstallationID"
            Me.m_tbxInstallationID.ReadOnly = True
            '
            'm_cbSendMetrics
            '
            resources.ApplyResources(Me.m_cbSendMetrics, "m_cbSendMetrics")
            Me.m_cbSendMetrics.Name = "m_cbSendMetrics"
            Me.m_cbSendMetrics.UseVisualStyleBackColor = True
            '
            'ucOptionsPrivacy
            '
            Me.BackColor = System.Drawing.SystemColors.Window
            Me.Controls.Add(Me.m_tlpPrivacy)
            Me.Controls.Add(Me.m_hdrName)
            Me.Name = "ucOptionsPrivacy"
            resources.ApplyResources(Me, "$this")
            Me.m_tlpPrivacy.ResumeLayout(False)
            Me.m_tlpPrivacy.PerformLayout()
            Me.m_tlpID.ResumeLayout(False)
            Me.m_tlpID.PerformLayout()
            Me.ResumeLayout(False)

        End Sub

        Private Sub OnCopyInstallationID(sender As Object, e As EventArgs) Handles m_btnCopy.Click
            Clipboard.SetText(Me.m_tbxInstallationID.Text)
        End Sub

    End Class

End Namespace
