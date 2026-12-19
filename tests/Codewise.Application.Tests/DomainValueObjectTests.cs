
namespace Codewise.Application.Tests;

[TestClass]
public sealed class DomainValueObjectTests
{
    [TestMethod]
    public void IdentifierSegment_AcceptsOnlyLowercaseKebabCaseIdentifiers()
    {
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("a/b", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("..", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("a:b", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("DomainEntity", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("domain_entity", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("domainEntity", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("domain--entity", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("-domain", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("domain-", "value"));
        Assert.Throws<ArgumentException>(() => IdentifierSegment.Create("1domain", "value"));
        Assert.AreEqual("safe-id", IdentifierSegment.Create("safe-id", "value").Value);
        Assert.AreEqual("domain-entity", IdentifierSegment.Create("domain-entity", "value").Value);
        Assert.AreEqual("domain2-entity3", IdentifierSegment.Create("domain2-entity3", "value").Value);
    }

    [TestMethod]
    public void TemplateMemberName_RejectsInvalidMembers()
    {
        Assert.Throws<ArgumentException>(() => TemplateMemberName.Create("Name", "value"));
        Assert.Throws<ArgumentException>(() => TemplateMemberName.Create("1name", "value"));
        Assert.Throws<ArgumentException>(() => TemplateMemberName.Create("valid_name1", "value"));
        Assert.AreEqual("valid-name1", TemplateMemberName.Create("valid-name1", "value").Value);
    }

    [TestMethod]
    public void IdentitiesAndPlaceholders_ValidateTheirIdentifiersAtConstruction()
    {
        Assert.Throws<ArgumentException>(() => new Module("module/id", "Module"));
        Assert.Throws<ArgumentException>(() => new Layer("..", "Layer"));
        Assert.Throws<ArgumentException>(() => new Boundary("a:b", "Boundary"));
        Assert.Throws<ArgumentException>(() => ComponentTypeKey.Create("module", "layer", "bad/id"));
        Assert.Throws<ArgumentException>(() =>
            new ComponentPlaceholder("bad/id", "Bad", PlaceholderValueKind.Text, false, []));
        Assert.Throws<ArgumentException>(() =>
            new PlaceholderField("Bad-Name", null, PlaceholderValueKind.Text, true, false, []));
    }
}
