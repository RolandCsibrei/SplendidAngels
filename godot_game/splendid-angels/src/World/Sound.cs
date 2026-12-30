using System.Collections.Generic;
using Godot;

namespace SplendidAngels.World;

/// <summary>Autoload that plays effects from audio/effects and loops music from audio/music.</summary>
public partial class Sound : Node
{
    private const int Voices = 14;

    private static Sound? _instance;
    private readonly Dictionary<string, AudioStream?> _streams = [];
    private readonly AudioStreamPlayer[] _voices = new AudioStreamPlayer[Voices];
    private readonly AudioStreamPlayer _music = new();
    private string _playing = "";
    private int _next;

    public static void Play(string name, float pitch = 1f) => _instance?.PlayEffect(name, pitch);

    /// <summary>Starts a track unless it is already playing. Tracks that exist per instrument are named "track_violin".</summary>
    public static void Music(string track, string instrument = "") =>
        _instance?.PlayMusic(instrument.Length > 0 ? $"{track}_{instrument}" : track);

    public override void _EnterTree()
    {
        _instance = this;
        ProcessMode = ProcessModeEnum.Always;
        foreach (var bus in new[] { "Music", "Effects" })
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, bus);
        }
        _music.Bus = "Music";
        AddChild(_music);
        for (var i = 0; i < Voices; i++)
            AddChild(_voices[i] = new AudioStreamPlayer { Bus = "Effects" });
        Settings.Load();
    }

    private void PlayEffect(string name, float pitch)
    {
        if (Stream($"res://audio/effects/{name}.wav") is not { } stream)
            return;
        var voice = _voices[_next];
        _next = (_next + 1) % Voices;
        voice.Stream = stream;
        voice.PitchScale = pitch * (float)GD.RandRange(0.96, 1.04);
        voice.Play();
    }

    private void PlayMusic(string name)
    {
        if (name == _playing || Stream($"res://audio/music/{name}.ogg") is not { } stream)
            return;
        _playing = name;
        if (stream is AudioStreamOggVorbis ogg)
            ogg.Loop = true;
        _music.Stream = stream;
        _music.Play();
    }

    private AudioStream? Stream(string path)
    {
        if (!_streams.TryGetValue(path, out var stream))
        {
            stream = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
            if (stream is null)
                GD.PushWarning($"Missing sound: {path}");
            _streams[path] = stream;
        }
        return stream;
    }
}
