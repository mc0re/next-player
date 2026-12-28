Imports AudioChannelLibrary


<TestClass>
<TestCategory("Audio output")>
Public Class EndpointLookupTest

#Region " Utility "

    Private Shared Function CreateEndpoints() As List(Of KeyValuePair(Of String, String))
        Return New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)("id-a", "{30D47451-F252-43CA-8D0A-0AB98BE74D15}"),
            New KeyValuePair(Of String, String)("id-b", Nothing),
            New KeyValuePair(Of String, String)("id-c", "x")
        }
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub EndpointLookup_GuidMatches_EndpointId()
        Dim id = EndpointLookup.MatchEndpointGuid(New Guid("30d47451-f252-43ca-8d0a-0ab98be74d15"), CreateEndpoints())

        Assert.AreEqual("id-a", id)
    End Sub


    <TestMethod>
    Public Sub EndpointLookup_NoGuidMatches_Nothing()
        Dim id = EndpointLookup.MatchEndpointGuid(Guid.NewGuid(), CreateEndpoints())

        Assert.IsNull(id)
    End Sub

#End Region

End Class
