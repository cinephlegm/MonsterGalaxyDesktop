using Xunit;
using MonsterGalaxy.Core;
namespace MonsterGalaxy.Core.Tests;
public class CollectionTests
{
 [Fact] public void CalculatesOnlyRecordedCompletion() { var p=CollectionProgress.Calculate([new MogaEntry{Name="A",Owned=true,Level=80,Ascension="Cosmos",Wishlist=true},new MogaEntry{Name="B",EvolutionPlan="User goal"}]); Assert.Equal(50,p.Percent); Assert.Equal(1,p.Level80); Assert.Equal(1,p.Cosmos); Assert.Equal(1,p.WantedOwned); Assert.Equal(1,p.EvolutionGoals); Assert.Equal(0,CollectionProgress.Calculate([]).Percent); }
 [Theory] [InlineData("=1+1")] [InlineData(" +SUM(1)")] [InlineData("@cmd")] [InlineData("-1")]
 public void CsvPreventsFormulaExecution(string value)=>Assert.StartsWith("\"'",CsvValue.Escape(value));
 [Fact] public void ValidatesLevelAndName() { Assert.Throws<InvalidDataException>(()=>new MogaEntry{Name="",Level=1}.Validate()); Assert.Throws<InvalidDataException>(()=>new MogaEntry{Name="A",Level=81}.Validate()); }
 [Fact] public void DailyAndWeeklyGoalsExpireByUtcPeriod() { var monday=new DateTimeOffset(2026,11,23,12,0,0,TimeSpan.Zero); var g=new PersonalGoal(Guid.NewGuid(),"Test","Daily",true,monday); Assert.True(g.IsCurrent(monday)); Assert.False(g.IsCurrent(monday.AddDays(1))); Assert.True((g with{Cadence="Weekly"}).IsCurrent(monday.AddDays(6))); Assert.False((g with{Cadence="Weekly"}).IsCurrent(monday.AddDays(7))); }
}
