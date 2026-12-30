using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SplendidAngels.Rules;
using Xunit;

namespace SplendidAngels.Tests;

public class RulesTests
{
    [Fact]
    public void Whichever_did_more_decides_how_a_shade_ends()
    {
        var fought = new GripMeter(100f);
        fought.Apply(60f, 0f);
        Assert.Equal(Ending.None, fought.Ending);
        fought.Apply(0f, 40f);
        Assert.Equal(Ending.Destroyed, fought.Ending);

        var calmed = new GripMeter(100f);
        calmed.Apply(40f, 0f);
        calmed.Apply(0f, 60f);
        Assert.Equal(Ending.Calmed, calmed.Ending);
    }

    [Fact]
    public void A_huge_last_hit_only_counts_for_what_was_left()
    {
        var grip = new GripMeter(100f);
        grip.Apply(0f, 80f);
        grip.Apply(500f, 0f);
        Assert.Equal(Ending.Calmed, grip.Ending);
    }

    [Fact]
    public void Splendour_can_only_be_spent_when_full()
    {
        var meter = new SplendourMeter();
        meter.Add(90f);
        Assert.False(meter.TrySpendAll());
        meter.Add(SplendourMeter.ForPerson);
        Assert.True(meter.TrySpendAll());
        Assert.Equal(0f, meter.Current);
    }

    [Fact]
    public void Levels_run_from_one_to_ten()
    {
        Assert.Equal(1, Experience.LevelFor(0f));
        Assert.Equal(2, Experience.LevelFor(Experience.TotalFor(2)));
        Assert.Equal(1, Experience.LevelFor(Experience.TotalFor(2) - 1f));
        Assert.Equal(Experience.TopLevel, Experience.LevelFor(1_000_000f));
    }

    [Fact]
    public void Each_level_gives_one_upgrade_and_an_upgrade_has_two_ranks()
    {
        var progress = new AngelProgress { Xp = Experience.TotalFor(4) };
        Assert.True(progress.TryUpgrade("violin"));
        Assert.True(progress.TryUpgrade("violin"));
        Assert.False(progress.TryUpgrade("violin"));
        Assert.True(progress.TryUpgrade("health"));
        Assert.False(progress.TryUpgrade("stamina"));
    }

    [Fact]
    public void Missions_open_one_after_another()
    {
        var finished = new List<string>();
        foreach (var mission in MissionList.All)
        {
            Assert.False(MissionList.IsGameFinished(finished));
            Assert.Equal([.. finished, mission], MissionList.All.Where(m => MissionList.IsOpen(m, finished)));
            finished.Add(mission);
        }
        Assert.True(MissionList.IsGameFinished(finished));
    }

    [Fact]
    public void A_save_survives_being_written_and_read()
    {
        var save = new SaveData { LastAngel = "lulu" };
        save.For("lulu").Xp = 300f;
        save.For("lulu").TryUpgrade("ink");
        save.Missions["station_1"] = new MissionResult { Angel = "lulu", Calmed = 3 };
        var read = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(save))!;
        Assert.Equal(300f, read.For("lulu").Xp);
        Assert.Equal(1, read.For("lulu").Rank("ink"));
        Assert.Equal(3, read.Missions["station_1"].Calmed);
    }
}
