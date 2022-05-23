Imports System.IO
Imports Newtonsoft.Json

Namespace Core.CacheManager
    Public Class JsonCacheSerializer
        Private Shared serializer As New JsonSerializer()

        Public Shared Sub Serialize(stream As Stream, obj As Object)
            Using writer = New StreamWriter(stream, Encoding.Default, 4096, True)
                Using jsonWriter = New JsonTextWriter(writer)
                    serializer.Serialize(jsonWriter, obj)
                    jsonWriter.Flush()
                End Using
            End Using
        End Sub

        Public Shared Function Deserialize(stream As Stream) As Object
            Using reader = New StreamReader(stream)
                Using jsonReader = New JsonTextReader(reader)
                    Return serializer.Deserialize(jsonReader)
                End Using
            End Using
        End Function
    End Class
End Namespace