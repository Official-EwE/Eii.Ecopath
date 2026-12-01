' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Public Interface IUsageMetrics

    Sub Monitor(core As cCore)

    Sub ApplicationStart()
    Sub ApplicationEnd()

    Sub FormActivated(identifier As String)
    Sub FormDeactivated(identifier As String)

    Sub RunStarted(identifier As String)
    Sub RunEnded(identifier As String)

End Interface
