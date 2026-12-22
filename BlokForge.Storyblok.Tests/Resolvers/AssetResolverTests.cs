using System.Text.Json.Nodes;
using BlokForge.Storyblok.Resolvers;

namespace BlokForge.Storyblok.Tests.Resolvers;

public sealed class AssetResolverTests
{
    [Fact]
    public void MergesMetadataByNumericIdWhilePreservingInlineValuesAndAssetFields()
    {
        var story = JsonNode.Parse("""
            {"content":{"image":{
              "fieldtype":"asset","id":3000000100,"filename":"/inline.jpg",
              "alt":"Inline alt","title":"Inline title","focus":"10x20:30x40",
              "meta_data":{"alt":"Inline metadata alt","existing":"keep","nullable":null}
            }}}
            """)!.AsObject();
        var assets = JsonNode.Parse("""
            [
              {"id":100,"meta_data":{"wrong":"unrelated"}},
              {"id":3000000100,"filename":"/catalog.jpg","alt":"Catalog alt","title":"Catalog title","focus":"0x0:0x0",
               "meta_data":{"alt":"Catalog metadata alt","title":"Catalog metadata title","nullable":"catalog",
                            "custom_license":"CC BY"}}
            ]
            """)!.AsArray();

        AssetResolver.Resolve([story], assets, true);

        var image = story["content"]!["image"]!;
        var metadata = Assert.IsType<JsonObject>(image["meta_data"]);
        Assert.Equal("Inline metadata alt", (string?)metadata["alt"]);
        Assert.Equal("Catalog metadata title", (string?)metadata["title"]);
        Assert.Equal("CC BY", (string?)metadata["custom_license"]);
        Assert.Equal("keep", (string?)metadata["existing"]);
        Assert.True(metadata.ContainsKey("nullable"));
        Assert.Null(metadata["nullable"]);
        Assert.False(metadata.ContainsKey("wrong"));
        Assert.Equal("/inline.jpg", (string?)image["filename"]);
        Assert.Equal("Inline alt", (string?)image["alt"]);
        Assert.Equal("Inline title", (string?)image["title"]);
        Assert.Equal("10x20:30x40", (string?)image["focus"]);
    }

    [Fact]
    public void UsesFirstDuplicateAndClonesMetadataForNestedAssetsAcrossRoots()
    {
        var first = JsonNode.Parse("""
            {"content":{"body":[{"component":"gallery","images":[
              {"fieldtype":"asset","id":51},
              {"fieldtype":"asset","id":51,"meta_data":{"alt":"Inline"}}
            ]}]}}
            """)!.AsObject();
        var second = JsonNode.Parse("""{"content":{"image":{"fieldtype":"asset","id":51}}}""")!.AsObject();
        var assets = JsonNode.Parse("""
            [
              {"id":51,"meta_data":{"alt":"First","custom":{"credits":["Original"]}}},
              {"id":51,"meta_data":{"alt":"Second","duplicate_only":true}}
            ]
            """)!.AsArray();
        var originalAssets = assets.DeepClone();

        AssetResolver.Resolve([first, second], assets, true);

        var images = first["content"]!["body"]![0]!["images"]!;
        var firstMetadata = Assert.IsType<JsonObject>(images[0]!["meta_data"]);
        var secondMetadata = Assert.IsType<JsonObject>(images[1]!["meta_data"]);
        var otherRootMetadata = Assert.IsType<JsonObject>(second["content"]!["image"]!["meta_data"]);
        Assert.Equal("First", (string?)firstMetadata["alt"]);
        Assert.Equal("Inline", (string?)secondMetadata["alt"]);
        Assert.Equal("First", (string?)otherRootMetadata["alt"]);
        Assert.All(new[] { firstMetadata, secondMetadata, otherRootMetadata }, metadata =>
        {
            Assert.False(metadata.ContainsKey("duplicate_only"));
            Assert.Equal("Original", (string?)metadata["custom"]!["credits"]![0]);
        });
        Assert.NotSame(firstMetadata, secondMetadata);
        Assert.NotSame(firstMetadata, otherRootMetadata);

        firstMetadata["custom"]!["credits"]![0] = "Changed";
        Assert.Equal("Original", (string?)secondMetadata["custom"]!["credits"]![0]);
        Assert.Equal("Original", (string?)otherRootMetadata["custom"]!["credits"]![0]);
        Assert.True(JsonNode.DeepEquals(originalAssets, assets));

        var firstPass = first.DeepClone();
        var secondPass = second.DeepClone();
        AssetResolver.Resolve([first, second], assets, true);

        Assert.True(JsonNode.DeepEquals(firstPass, first));
        Assert.True(JsonNode.DeepEquals(secondPass, second));
        Assert.True(JsonNode.DeepEquals(originalAssets, assets));
    }

    [Fact]
    public void LeavesExternalUnmatchedAndMetadataLessAssetsUnchanged()
    {
        var story = JsonNode.Parse("""
            {"content":{"images":[
              {"fieldtype":"asset","id":51,"is_external_url":true,"meta_data":{"alt":"External"}},
              {"fieldtype":"asset","id":52},
              {"fieldtype":"asset","id":53,"meta_data":{"alt":"Inline"}},
              {"fieldtype":"asset","id":54},
              {"fieldtype":"asset","id":"51"}
            ]}}
            """)!.AsObject();
        var assets = JsonNode.Parse("""
            [
              {"id":51,"meta_data":{"title":"Catalog"}},
              {"id":53},
              {"id":54,"meta_data":null}
            ]
            """)!.AsArray();
        var original = story.DeepClone();

        AssetResolver.Resolve([story], assets, true);

        Assert.True(JsonNode.DeepEquals(original, story));
    }
}
