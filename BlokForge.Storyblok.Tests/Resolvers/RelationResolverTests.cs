using System.Text.Json;
using System.Text.Json.Nodes;
using BlokForge.Storyblok.Resolvers;
using BlokForge.Storyblok.Tests.Infrastructure;

namespace BlokForge.Storyblok.Tests.Resolvers;

public sealed class RelationResolverTests
{
    private const string Root = "00000000-0000-4000-8000-000000000001";
    private const string First = "00000000-0000-4000-8000-000000000002";
    private const string Second = "00000000-0000-4000-8000-000000000003";
    private const string Third = "00000000-0000-4000-8000-000000000004";

    [Fact]
    public void ResolvesOnlyRequestedFieldsAndInsertsIndependentContentClones()
    {
        var response = TestResponses.Parse($$$"""
            {
              "story": {
                "uuid": "{{{Root}}}", "name": "Original", "id": 3000000000,
                "content": {
                  "component": "page", "author": "{{{First}}}", "other": "{{{First}}}",
                  "authors": ["{{{Second}}}", "{{{First}}}"],
                  "body": [{"component": "section", "author": "{{{First}}}", "uuid": "{{{First}}}"}]
                }
              },
              "rels": [
                {"uuid": "{{{First}}}", "content": {
                  "component": "person", "_uid": "{{{Third}}}", "name": "First", "mentor": "{{{Second}}}"
                }},
                {"uuid": "{{{Second}}}", "content": {"component": "person", "name": "Second"}}
              ],
              "cv": 1717516800
            }
            """);
        var originalRelations = response.Relations!.DeepClone();

        RelationResolver.Resolve(response, ["page.author", "page.authors", "section.author", "person.mentor"]);

        var content = response.Story["content"]!;
        var author = Assert.IsType<JsonObject>(content["author"]);
        var nestedAuthor = Assert.IsType<JsonObject>(content["body"]![0]!["author"]);
        var authors = Assert.IsType<JsonArray>(content["authors"]);
        Assert.Equal("person", (string?)author["component"]);
        Assert.Equal(Third, (string?)author["_uid"]);
        Assert.Equal("Second", (string?)author["mentor"]!["name"]);
        Assert.Equal("First", (string?)nestedAuthor["name"]);
        Assert.Collection(authors,
            first => Assert.Equal("Second", (string?)first!["name"]),
            second => Assert.Equal("First", (string?)second!["name"]));
        Assert.NotSame(author, nestedAuthor);
        Assert.NotSame(author["mentor"], nestedAuthor["mentor"]);
        author["mentor"]!["name"] = "Changed";
        Assert.Equal("Second", (string?)nestedAuthor["mentor"]!["name"]);
        Assert.Equal("Second", (string?)authors[1]!["mentor"]!["name"]);
        Assert.Equal(First, (string?)content["other"]);
        Assert.Equal(First, (string?)content["body"]![0]!["uuid"]);
        Assert.Equal(Root, (string?)response.Story["uuid"]);
        Assert.Equal("Original", (string?)response.Story["name"]);
        Assert.Equal(3000000000L, (long?)response.Story["id"]);
        Assert.Equal(1717516800L, response.CacheVersion);
        Assert.True(JsonNode.DeepEquals(originalRelations, response.Relations));
    }

    [Fact]
    public void LeavesContentUnchangedWhenNoFieldsAreRequested()
    {
        var response = TestResponses.Parse(TestResponses.Read("settings"));
        var original = response.Story.DeepClone();

        RelationResolver.Resolve(response, []);

        Assert.True(JsonNode.DeepEquals(original, response.Story));
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("null")]
    [InlineData("\"not-a-uuid\"")]
    [InlineData("\"" + Second + "\"")]
    public void CurrentlyReplacesEmptyAndUnresolvableScalarReferencesWithNull(string reference)
    {
        var response = TestResponses.Parse($$$"""
            {
              "story": {"content": {"component": "page", "author": {{{reference}}}}},
              "rels": [{"uuid": "{{{First}}}", "content": {"component": "person"}}]
            }
            """);

        RelationResolver.Resolve(response, ["page.author"]);

        var content = Assert.IsType<JsonObject>(response.Story["content"]);
        Assert.True(content.ContainsKey("author"));
        Assert.Null(content["author"]);
    }

    [Fact]
    public void CurrentlyKeepsArrayPositionsAndReplacesUnresolvableEntriesWithNull()
    {
        var response = TestResponses.Parse($$$"""
            {
              "story": {"content": {
                "component": "page", "authors": ["{{{First}}}", "{{{Second}}}", "bad", "{{{Third}}}", "{{{First}}}"],
                "editors": []
              }},
              "rels": [
                {"uuid": "{{{First}}}", "content": {"component": "person", "name": "First"}},
                {"uuid": "{{{Second}}}"},
                {"content": {"component": "person", "name": "Missing UUID"}}
              ]
            }
            """);

        RelationResolver.Resolve(response, ["page.authors", "page.editors"]);

        var content = response.Story["content"]!;
        Assert.Collection(Assert.IsType<JsonArray>(content["authors"]),
            item => Assert.Equal("First", (string?)item!["name"]),
            item => Assert.Null(item),
            item => Assert.Null(item),
            item => Assert.Null(item),
            item => Assert.Equal("First", (string?)item!["name"]));
        Assert.Empty(Assert.IsType<JsonArray>(content["editors"]));
    }

    [Theory]
    [InlineData("")]
    [InlineData(", \"rels\": []")]
    public void NormalizesEmptyRequestedReferenceEvenWithoutRelations(string relations)
    {
        var response = TestResponses.Parse($$$"""
            {"story": {"content": {"component": "page", "author": "", "other": "{{{First}}}"}} {{{relations}}}}
            """);

        RelationResolver.Resolve(response, ["page.author"]);

        var content = response.Story["content"]!;
        Assert.Equal(First, (string?)content["other"]);
        Assert.Null(content["author"]);
    }

    [Fact]
    public void ResolvingAgainPreservesAlreadyMaterializedContent()
    {
        var response = TestResponses.Parse(TestResponses.Read("settings"));
        string[] fields = ["settings.main_navigation"];
        RelationResolver.Resolve(response, fields);
        var expected = Assert.IsType<JsonObject>(response.Story["content"]!["main_navigation"]).DeepClone();

        RelationResolver.Resolve(response, fields);

        var actual = response.Story["content"]!["main_navigation"];
        Assert.True(JsonNode.DeepEquals(expected, actual), "A second pass removed the materialized relation.");
    }

    [Fact]
    public void PreservesMaterializedArrayEntriesAndResolvesTheirNestedReferences()
    {
        var response = TestResponses.Parse($$$"""
            {
              "story": {"content": {
                "component": "page",
                "authors": [{"component": "person", "mentor": "{{{Second}}}"}, "{{{First}}}"],
                "editors": []
              }},
              "rels": [
                {"uuid": "{{{First}}}", "content": {"component": "person", "name": "First"}},
                {"uuid": "{{{Second}}}", "content": {"component": "person", "name": "Second"}}
              ]
            }
            """);
        var content = response.Story["content"]!;
        var authors = Assert.IsType<JsonArray>(content["authors"]);
        var materialized = authors[0];
        var originalRelations = response.Relations!.DeepClone();
        string[] fields = ["page.authors", "page.editors", "person.mentor"];

        RelationResolver.Resolve(response, fields);
        var firstPass = response.Story.DeepClone();
        RelationResolver.Resolve(response, fields);

        Assert.Same(materialized, authors[0]);
        Assert.Equal("Second", (string?)authors[0]!["mentor"]!["name"]);
        Assert.Equal("First", (string?)authors[1]!["name"]);
        Assert.Empty(Assert.IsType<JsonArray>(content["editors"]));
        Assert.True(JsonNode.DeepEquals(firstPass, response.Story));
        Assert.True(JsonNode.DeepEquals(originalRelations, response.Relations));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void StopsAtTheRootUuidInCircularReferenceChains(int intermediateStories)
    {
        string[] chain = [Root, First, Second];
        var response = TestResponses.Parse($$$"""
            {
              "story": {"uuid": "{{{Root}}}", "content": {"component": "node", "next": "{{{chain[intermediateStories == 0 ? 0 : 1]}}}"}},
              "rels": [
                {"uuid": "{{{Root}}}", "content": {"component": "node", "name": "Root", "next": "{{{First}}}"}},
                {"uuid": "{{{First}}}", "content": {"component": "node", "name": "First", "next": "{{{chain[intermediateStories == 2 ? 2 : 0]}}}"}},
                {"uuid": "{{{Second}}}", "content": {"component": "node", "name": "Second", "next": "{{{Root}}}"}}
              ]
            }
            """);

        RelationResolver.Resolve(response, ["node.next"]);

        var node = response.Story["content"]!;
        string[] names = ["First", "Second"];
        foreach (var name in names.Take(intermediateStories))
        {
            node = Assert.IsType<JsonObject>(node["next"]);
            Assert.Equal(name, (string?)node["name"]);
        }

        Assert.Null(node["next"]);
    }

    [Fact]
    public void StopsWhenARelatedStoryRepeatsWithinTheSameBranch()
    {
        var response = TestResponses.Parse($$$"""
            {
              "story": {"uuid": "{{{Root}}}", "content": {"component": "node", "next": "{{{First}}}"}},
              "rels": [
                {"uuid": "{{{First}}}", "content": {"component": "node", "next": "{{{Second}}}"}},
                {"uuid": "{{{Second}}}", "content": {"component": "node", "next": "{{{First}}}"}}
              ]
            }
            """);

        RelationResolver.Resolve(response, ["node.next"]);

        var first = Assert.IsType<JsonObject>(response.Story["content"]!["next"]);
        var second = Assert.IsType<JsonObject>(first["next"]);
        Assert.Null(second["next"]);
    }

    [Fact]
    public void DenseMutualRelationsMaterializeOnlyTwoLevels()
    {
        string[] ids = [First, Second, Third, "00000000-0000-4000-8000-000000000005"];
        var response = TestResponses.Parse(JsonSerializer.Serialize(new
        {
            story = new { uuid = Root, content = new { component = "node", peers = ids } },
            rels = ids.Select(id => new
            {
                uuid = id,
                content = new { component = "node", name = id, peers = ids.Where(peer => peer != id) }
            })
        }));

        RelationResolver.Resolve(response, ["node.peers"]);

        var firstLevel = Assert.IsType<JsonArray>(response.Story["content"]!["peers"]);
        Assert.Equal(ids, firstLevel.Select(peer => (string?)peer!["name"]));
        Assert.All(firstLevel, peer =>
        {
            var secondLevel = Assert.IsType<JsonArray>(peer!["peers"]);
            Assert.Equal(ids.Where(id => id != (string?)peer["name"]),
                secondLevel.Select(nested => (string?)nested!["name"]));
            Assert.All(secondLevel, nested =>
            {
                var thirdLevel = Assert.IsType<JsonArray>(nested!["peers"]);
                Assert.Equal(3, thirdLevel.Count);
                Assert.All(thirdLevel, unresolved => Assert.Null(unresolved));
            });
        });
    }

    [Fact]
    public void LongChainStopsAfterTwoRelationsEvenInsideDeeplyNestedComponents()
    {
        var ids = Enumerable.Range(10, 8).Select(index => $"00000000-0000-4000-8000-{index:D12}").ToArray();
        var json = $$$"""
            {"story":{"uuid":"{{{Root}}}","content":{"component":"page","body":[
              {"component":"section","columns":[{"component":"column","blocks":[
                {"component":"node","next":"{{{ids[0]}}}"}
              ]}]}
            ]} } }
            """;
        var root = JsonNode.Parse(json)!["story"]!;
        var relations = JsonSerializer.SerializeToNode(ids.Select((id, index) => new
        {
            uuid = id,
            content = new { component = "node", name = id, next = ids.ElementAtOrDefault(index + 1) }
        }))!.AsArray();

        RelationResolver.Resolve([root.AsObject()], relations, ["node.next"]);

        var nested = root["content"]!["body"]![0]!["columns"]![0]!["blocks"]![0]!;
        var first = Assert.IsType<JsonObject>(nested["next"]);
        Assert.Equal(ids[0], (string?)first["name"]);
        var second = Assert.IsType<JsonObject>(first["next"]);
        Assert.Equal(ids[1], (string?)second["name"]);
        Assert.True(second.ContainsKey("next"));
        Assert.Null(second["next"]);
    }

    [Fact]
    public void RelationResolutionPropagatesCancellationWithoutMutatingStory()
    {
        var response = TestResponses.Parse(TestResponses.Read("settings"));
        var original = response.Story.DeepClone();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var exception = Assert.Throws<OperationCanceledException>(
            () => RelationResolver.Resolve(response, ["settings.main_navigation"], cancellation.Token));

        Assert.Equal(cancellation.Token, exception.CancellationToken);
        Assert.True(JsonNode.DeepEquals(original, response.Story));
    }
}
