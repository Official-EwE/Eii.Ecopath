' SPDX-License-Identifier: EUPL-1.2
' This file is part of Ecopath with Ecosim (EwE).
' Copyright © 1991– Ecopath International Initiative (EII)

Imports EwEUtils.Utilities


Namespace Style

    ''' ---------------------------------------------------------------------------
    ''' <summary>
    ''' Class for providing a textual description of a <see cref="Char">character</see>.
    ''' </summary>
    ''' ---------------------------------------------------------------------------
    Public Class cCRegionFormatter
        Implements ITypeFormatter

        Public Overloads Function ToString(value As Object, Optional descriptor As eDescriptorTypes = eDescriptorTypes.Name) As String _
            Implements ITypeFormatter.ToString

            Debug.Assert(value.GetType.IsAssignableFrom(Me.GetDescribedType()))

            Dim iRegion As Integer = DirectCast(value, Integer)
            If (iRegion = 0) Then Return My.Resources.HEADER_REGIONS_ALL
            Return cStringUtils.Localize("{0} {1}", My.Resources.HEADER_REGION, iRegion)

        End Function

        Public Function GetDescribedType() As System.Type _
            Implements ITypeFormatter.GetDescribedType
            Return GetType(Integer)
        End Function

    End Class

End Namespace ' Style

