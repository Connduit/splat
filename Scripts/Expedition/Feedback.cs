using Godot;
using System;
using System.Collections.Generic;

namespace Expedition;

public partial class Feedback : Node
{
    private readonly Dictionary<string, AudioStreamPlayer> _players = new();
    public override void _Ready()
    {
        foreach (var (name, frequency) in new[] { ("fire", 580), ("pickup", 1020), ("hurt", 110), ("gate", 340) })
        {
            int count = name == "gate" ? 10000 : 3200;
            var data = new byte[count * 2];
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / count;
                double phase = Math.Tau * frequency * i / 22050 * (1 + (name == "pickup" ? .3 : -.35) * t);
                short sample = (short)(Math.Sin(phase) * 4500 * Math.Min(1, t * 40) * (1 - t) * (1 - t));
                data[i * 2] = (byte)sample;
                data[i * 2 + 1] = (byte)(sample >> 8);
            }
            var player = new AudioStreamPlayer
            {
                Stream = new AudioStreamWav
                {
                    Format = AudioStreamWav.FormatEnum.Format16Bits,
                    MixRate = 22050,
                    Data = data
                }
            };
            AddChild(player);
            _players[name] = player;
        }
    }
    public void Play(string cue)
    {
        if (DisplayServer.GetName() != "headless") _players[cue].Play();
    }
}
