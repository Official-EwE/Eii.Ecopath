' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)


''' ---------------------------------------------------------------------------
''' <summary>
''' Light-weight implementation of F1-driven application-wide help support.
''' </summary>
''' ---------------------------------------------------------------------------
Public Class cHelp
    Implements IMessageFilter

#Region " Private bits "

    Private Class cHelpTopic

        Private m_strTopic As String = ""
        Private m_strAltURL As String = ""

        Public Sub New(strTopic As String, Optional strAltURL As String = "")
            Me.m_strTopic = strTopic
            Me.m_strAltURL = strAltURL
        End Sub

        Public ReadOnly Property Topic() As String
            Get
                Return Me.m_strTopic
            End Get
        End Property

        Public ReadOnly Property AltURL() As String
            Get
                Return Me.m_strAltURL
            End Get
        End Property

    End Class

    ''' <summary>The owner of the app help.</summary>
    Private m_ctlOwner As Control = Nothing
    ''' <summary>Local help file.</summary>
    Private m_strHelpFile As String = ""
    ''' <summary>Help URL to invoke for a control without help text set.</summary>
    Private m_strDefaultHelpURL As String = ""
    ''' <summary>Subdirectory for content pages within the help file.</summary>
    Private m_strHelpRoot As String = ""
    ''' <summary>Control that currently has the help focus.</summary>
    Private m_ctlContext As Control = Nothing
    ''' <summary>Dictionary of help topics.</summary>
    Private m_dtHelpTopics As New Dictionary(Of Control, cHelpTopic)

#End Region ' Private bits

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Private constructor to enforce Singleton
    ''' </summary>
    ''' <param name="strHelpFile">Path to the help file to use.</param>
    ''' -----------------------------------------------------------------------
    Public Sub New(ctlOwner As Control,
                   strHelpFile As String)

        ' Remember owner
        Me.m_ctlOwner = ctlOwner
        ' Set help file
        Me.m_strHelpFile = strHelpFile

        ' Start listening for 'F1' key presses
        Application.AddMessageFilter(Me)

    End Sub

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Set the help URL to display for a particular control.
    ''' </summary>
    ''' <param name="ctl">The control to set the help URL for.</param>
    ''' <param name="strAltURL">Alternate master help file URL, if any.</param>
    ''' <remarks>Note that this method does NOT capture the help focus.</remarks>
    ''' -----------------------------------------------------------------------
    Public WriteOnly Property HelpTopic(ctl As Control, Optional strAltURL As String = "") As String
        Set(strURL As String)
            ' Safety check
            If (ctl Is Nothing) Then Return
            ' Clear
            'If Me.m_dtHelpTopics.ContainsKey(ctl) Then Me.m_dtHelpTopics.Remove(ctl)
            'If Object.ReferenceEquals(ctl, Me.ActiveHelpControl) Then Me.ActiveHelpControl = Nothing
            If Not String.IsNullOrEmpty(strURL) Then Me.m_dtHelpTopics.Add(ctl, New cHelpTopic(strURL, strAltURL))
        End Set
    End Property

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Get/set the control that is currently active for displaying help.
    ''' </summary>
    ''' -----------------------------------------------------------------------
    Public Property ActiveHelpControl() As Control
        Get
            Return Me.m_ctlContext
        End Get
        Set(ctl As Control)
            Me.m_ctlContext = ctl
            Me.RemoveDeadWood()
        End Set
    End Property

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Show help!
    ''' </summary>
    ''' -----------------------------------------------------------------------
    Public Sub ShowHelp()

        Dim ctl As Control = Me.m_ctlContext
        Dim topic As cHelpTopic = Nothing

        If ctl Is Nothing Then ctl = Me.m_ctlOwner

        If ctl Is Nothing Then Return
        If Me.m_dtHelpTopics.ContainsKey(ctl) Then

            topic = Me.m_dtHelpTopics(ctl)
            Dim baseURL As String = If(String.IsNullOrEmpty(topic.AltURL), Me.m_strHelpFile, topic.AltURL)
            Dim url As String = baseURL.TrimEnd("/"c) & "/" & topic.Topic.TrimStart("/"c)
            Help.ShowHelp(ctl, url)
        Else
            Help.ShowHelp(ctl, Me.m_strHelpFile)
        End If

    End Sub

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' Detach help from UI components.
    ''' </summary>
    ''' -----------------------------------------------------------------------
    Public Sub Clear()
        Me.m_dtHelpTopics.Clear()
        Me.m_ctlContext = Nothing
    End Sub

    ''' -----------------------------------------------------------------------
    ''' <summary>
    ''' 
    ''' </summary>
    ''' <param name="message"></param>
    ''' <returns></returns>
    ''' -----------------------------------------------------------------------
    Private Function PreFilterMessage(ByRef message As Message) As Boolean _
        Implements IMessageFilter.PreFilterMessage

        Select Case CInt(message.Msg)

            Case &H100 ' Key down
                If CInt(message.WParam) = CInt(Keys.F1) Then
                    Me.ShowHelp()
                End If

        End Select

    End Function

    Private Sub RemoveDeadWood()
        Dim lDeadWood As New List(Of Control)
        For Each ctrl As Control In Me.m_dtHelpTopics.Keys()
            If (ctrl.IsDisposed) Then lDeadWood.Add(ctrl)
        Next
        For Each ctrl As Control In lDeadWood
            Me.m_dtHelpTopics.Remove(ctrl)
        Next
    End Sub

End Class
