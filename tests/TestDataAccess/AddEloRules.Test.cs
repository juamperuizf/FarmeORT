using DataAccess.Migrations;
using Domain.Entities;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace TestDataAccess;

[TestClass]
public class AddEloRulesTests
{
    [TestMethod]
    public void Should_AssignStandardRuleToExistingTournaments_When_MigrationRuns()
    {
        var operations = new AddEloRules().UpOperations;

        var column = operations.OfType<AddColumnOperation>()
            .Single(operation => operation.Table == "Tournaments" && operation.Name == "EloRuleId");
        Assert.AreEqual(EloRule.StandardId, column.DefaultValue);
        var standard = operations.OfType<InsertDataOperation>().Single(operation => operation.Table == "EloRules");
        Assert.AreEqual(EloRule.StandardId, standard.Values[0, 0]);
        Assert.AreEqual(32, standard.Values[0, 1]);
        Assert.AreEqual("Estándar", standard.Values[0, 2]);
    }

    [TestMethod]
    public void Should_CreateRulesBeforeLinkingTournaments_When_MigrationRuns()
    {
        var operations = new AddEloRules().UpOperations.ToList();

        var insertIndex = operations.FindIndex(operation => operation is InsertDataOperation);
        var foreignKeyIndex = operations.FindIndex(operation => operation is AddForeignKeyOperation);
        Assert.IsGreaterThanOrEqualTo(0, insertIndex);
        Assert.IsGreaterThan(insertIndex, foreignKeyIndex);
    }
}
