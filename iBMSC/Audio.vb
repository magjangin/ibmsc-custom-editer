Imports NVorbis
Imports CSCore
Imports CSCore.Codecs
Imports CSCore.SoundOut

Module Audio
    Dim Output As WasapiOut
    Dim Source As IWaveSource
    Dim CodecRegistered As Boolean = False

    Public Sub Initialize()
        If Not CodecRegistered Then
            CodecFactory.Instance.Register("ogg", New CodecFactoryEntry(Function(s)
                                                                            Return New NVorbisSource(s).ToWaveSource()
                                                                        End Function, ".ogg"))
            CodecRegistered = True
        End If

        Try
            Output = New WasapiOut()
        Catch ex As Exception
            Output = Nothing
        End Try
    End Sub

    Public Sub Finalize()
        Try
            If Output IsNot Nothing Then
                Output.Stop()
            End If
        Catch ex As Exception
        End Try

        If Source IsNot Nothing Then
            Try
                Source.Dispose()
            Catch ex As Exception
            End Try
            Source = Nothing
        End If

        If Output IsNot Nothing Then
            Try
                Output.Dispose()
            Catch ex As Exception
            End Try
            Output = Nothing
        End If
    End Sub

    Public Function CheckFilename(ByVal filename As String) As String
        If String.IsNullOrEmpty(filename) Then Return ""
        If File.Exists(filename) Then
            Return filename
        End If
        Dim ext = Path.GetExtension(filename)
        If String.Equals(ext, ".ogg", StringComparison.OrdinalIgnoreCase) Then
            Dim wpath = Path.ChangeExtension(filename, ".wav")
            Return If(File.Exists(wpath), wpath, filename)
        End If
        If String.Equals(ext, ".wav", StringComparison.OrdinalIgnoreCase) Then
            Dim opath = Path.ChangeExtension(filename, ".ogg")
            Return If(File.Exists(opath), opath, filename)
        End If
        Return filename
    End Function

    Public Sub Play(ByVal filename As String)
        StopAndDisposeSource()

        If String.IsNullOrEmpty(filename) Then
            Return
        End If

        Dim fn = CheckFilename(filename)
        If Not File.Exists(fn) Then
            Return
        End If

        If Output Is Nothing Then
            Try
                Output = New WasapiOut()
            Catch ex As Exception
                Output = Nothing
                Return
            End Try
        End If

        Try
            Source = CodecFactory.Instance.GetCodec(fn)
            Output.Initialize(Source)
            Output.Play()
        Catch ex As Exception
            StopAndDisposeSource()
        End Try
    End Sub

    Private Sub StopAndDisposeSource()
        If Output IsNot Nothing Then
            Try
                Output.Stop()
            Catch ex As Exception
            End Try
        End If

        If Source IsNot Nothing Then
            Try
                Source.Dispose()
            Catch ex As Exception
            End Try
            Source = Nothing
        End If
    End Sub

    Public Sub StopPlaying()
        If Output IsNot Nothing Then
            Try
                Output.Stop()
            Catch ex As Exception
            End Try
        End If
    End Sub
End Module

Class NVorbisSource
    Implements CSCore.ISampleSource
    Dim _stream As Stream
    Dim _vorbisReader As VorbisReader
    Dim _waveFormat As WaveFormat
    Dim _disposed As Boolean

    Public Sub New(stream As Stream)
        If stream Is Nothing OrElse Not stream.CanRead Then
            Throw New ArgumentException("stream")
        End If
        _stream = stream
        _vorbisReader = New VorbisReader(stream, True)
        _waveFormat = New WaveFormat(_vorbisReader.SampleRate, 32, _vorbisReader.Channels, AudioEncoding.IeeeFloat)
    End Sub

    Public ReadOnly Property CanSeek As Boolean Implements IAudioSource.CanSeek
        Get
            Return _stream IsNot Nothing AndAlso _stream.CanSeek
        End Get
    End Property

    Public ReadOnly Property WaveFormat As WaveFormat Implements IAudioSource.WaveFormat
        Get
            Return _waveFormat
        End Get
    End Property

    Public ReadOnly Property Length As Long Implements IAudioSource.Length
        Get
            Return If(CanSeek, CLng(_vorbisReader.TotalTime.TotalSeconds * _waveFormat.SampleRate * _waveFormat.Channels), 0L)
        End Get
    End Property

    Public Property Position As Long Implements IAudioSource.Position
        Get
            Return If(CanSeek, CLng(_vorbisReader.DecodedTime.TotalSeconds * _vorbisReader.SampleRate * _vorbisReader.Channels), 0L)
        End Get
        Set(value As Long)
            If Not CanSeek Then
                Throw New InvalidOperationException("Can't seek this stream.")
            End If
            If value < 0 OrElse value >= Length Then
                Throw New ArgumentOutOfRangeException("value")
            End If
            _vorbisReader.DecodedTime = TimeSpan.FromSeconds(CDbl(value) / _vorbisReader.SampleRate / _vorbisReader.Channels)
        End Set
    End Property


    Public Function Read(buffer As Single(), offset As Integer, count As Integer) As Integer Implements ISampleSource.Read
        If _disposed OrElse _vorbisReader Is Nothing Then Return 0
        Return _vorbisReader.ReadSamples(buffer, offset, count)
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        If Not _disposed Then
            _disposed = True
            If _vorbisReader IsNot Nothing Then
                Try
                    _vorbisReader.Dispose()
                Catch ex As Exception
                End Try
                _vorbisReader = Nothing
            End If
            If _stream IsNot Nothing Then
                Try
                    _stream.Dispose()
                Catch ex As Exception
                End Try
                _stream = Nothing
            End If
        End If
    End Sub

End Class
