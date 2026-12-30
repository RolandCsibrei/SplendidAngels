using System;
using System.Collections.Generic;

namespace SplendidAngels.Skills;

/// <summary>Looks up the skill ids used in the angels' .tres files.</summary>
public static class SkillBook
{
    private static readonly Dictionary<string, Func<Skill>> Makers = new()
    {
        ["sewing"] = () => new Sewing(),
        ["violin"] = () => new Violin(),
        ["ink"] = () => new InkDrawing(),
        ["piano"] = () => new Piano(),
        ["red"] = () => new RedPencil(),
        ["blue"] = () => new BluePencil(),
        ["green"] = () => new GreenPencil(),
    };

    public static Skill Make(string id) => Makers[id]();
}
