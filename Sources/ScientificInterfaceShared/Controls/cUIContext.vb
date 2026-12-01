' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports System.Threading
Imports ScientificInterfaceShared.Commands
Imports ScientificInterfaceShared.Properties
Imports ScientificInterfaceShared.Style

Namespace Controls

    ''' =======================================================================
    ''' <summary>
    ''' Helper class, provides <see cref="IUIElement">User Interface</see>
    ''' elements with contextual information such as the core instance to
    ''' use, a style guide reference, and other centrally accessible elements.
    ''' </summary>
    ''' =======================================================================
    Public Class cUIContext

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Constructor, which will also instantiate a unique <see cref="SessionID"/>
        ''' </summary>
        ''' <param name="core">The <see cref="cCore">core</see> that a UI can interact with.</param>
        ''' <param name="sg">The <see cref="cStyleGuide">style guide</see> that a UI can interact with.</param>
        ''' <param name="propman">The <see cref="PropertyManager">property manager</see> that any UI can interact with, if available.</param>
        ''' <param name="cmdhandler">The <see cref="cCommandHandler">EwE command handler</see>, if available.</param>
        ''' <param name="formpos">The central <see cref="cFormSettings">EwE-wide form settings provider</see>, if available.</param>
        ''' <param name="frmMain">The EwE main form, if available.</param>
        ''' <param name="help">The <see cref="cHelp">EwE help provider</see>, if available.</param>
        ''' <param name="syncObj">The <see cref="SynchronizationContext"/> for marshalling calls to the main EwE thread, if available.</param>
        ''' -------------------------------------------------------------------
        Public Sub New(core As cCore,
                       sg As cStyleGuide,
                       Optional propman As cPropertyManager = Nothing,
                       Optional cmdhandler As cCommandHandler = Nothing,
                       Optional frmMain As Form = Nothing,
                       Optional formpos As cFormSettings = Nothing,
                       Optional help As cHelp = Nothing,
                       Optional syncObj As SynchronizationContext = Nothing,
                       Optional metrics As IUsageMetrics = Nothing)

            Debug.Assert(core IsNot Nothing)
            Debug.Assert(sg IsNot Nothing)

            Me.Core = core
            Me.StyleGuide = sg
            Me.PropertyManager = propman
            Me.CommandHandler = cmdhandler
            Me.FormMain = frmMain
            Me.FormSettings = formpos
            Me.Help = help
            Me.SyncObject = syncObj
            Me.Metrics = metrics
        End Sub

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="cCore">core</see> that a UI can interact with.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property Core() As cCore

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="cStyleGuide">style guide</see> that a UI can
        ''' interact with.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property StyleGuide() As cStyleGuide

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="cPropertyManager">property manager</see> that a 
        ''' UI can interact with.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property PropertyManager() As cPropertyManager

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="cCommandHandler">command handler</see> that a 
        ''' UI can interact with.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property CommandHandler() As cCommandHandler

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the main EwE form for centering pop-up dialogs, obtaining the
        ''' application title, etc.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property FormMain() As Form

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="cFormSettings">form settings manager</see> that a 
        ''' UI can interact with.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property FormSettings() As cFormSettings

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="cHelp">application help</see> that a UI can 
        ''' interact with.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property Help() As cHelp

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="SynchronizationContext">synchronization object</see> 
        ''' that the user interface was created on.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property SyncObject() As SynchronizationContext

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the name this version of EwE is registered to. This is for
        ''' display purposes only.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property RegisteredOwner As String
            Get
                Return Me.Core.License.Owner
            End Get
        End Property

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the date that this registered EwE version expires. This is for
        ''' display purposes only.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property RegisteredExpiration As Date
            Get
                Return Me.Core.License.Expiry
            End Get
        End Property

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the unique ID for this desktop application instance.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property SessionID As String = Guid.NewGuid().ToString("D")

        ''' -------------------------------------------------------------------
        ''' <summary>
        ''' Get the <see cref="IUsageMetrics">usage metrics</see> that a UI can 
        ''' interact with.
        ''' </summary>
        ''' -------------------------------------------------------------------
        Public ReadOnly Property Metrics As IUsageMetrics

    End Class

End Namespace ' Controls
