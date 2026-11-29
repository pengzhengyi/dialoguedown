using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;
using static DialogueDown.TestSupport.SpeechFactory;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class OfferWriterTests
{
    private readonly OfferWriter _writer = new();

    [Fact]
    public void Write_ANumberedMenu_PreservesOptionOrderAndAvailability()
    {
        var offer = new Offer(
            Ordered: true,
            Options:
            [
                new([Text("Go west")], Available: false),
                new([Text("Go east")], Available: true),
            ]);

        AssertWriteEquals(_writer.Write, offer, """
            {
                "offer": {
                    "ordered": true,
                    "options": [
                        {
                            "label": [{ "kind": "text", "text": "Go west" }],
                            "available": false
                        },
                        {
                            "label": [{ "kind": "text", "text": "Go east" }],
                            "available": true
                        }
                    ]
                }
            }
            """);
    }

    [Fact]
    public void Write_ABulletedMenu_PreservesOptionOrderAndIncludesFalseOrderingFlag()
    {
        var offer = new Offer(
            Ordered: false,
            Options:
            [
                new([Text("Go west")], Available: true),
                new([Text("Go east")], Available: true),
            ]);

        AssertWriteEquals(_writer.Write, offer, """
            {
                "offer": {
                    "ordered": false,
                    "options": [
                        {
                            "label": [{ "kind": "text", "text": "Go west" }],
                            "available": true
                        },
                        {
                            "label": [{ "kind": "text", "text": "Go east" }],
                            "available": true
                        }
                    ]
                }
            }
            """);
    }

    [Fact]
    public void Write_AStructuredLabel_PreservesNestedFragmentsAndOmitsAbsentValues()
    {
        var offer = new Offer(
            Ordered: false,
            Options: [new([Text("Go "), Bold(Italic("east")), Tag("quiet")], Available: true)]);

        AssertWriteEquals(_writer.Write, offer, """
            {
                "offer": {
                    "ordered": false,
                    "options": [
                        {
                            "label": [
                                { "kind": "text", "text": "Go " },
                                {
                                    "kind": "styled",
                                    "style": "bold",
                                    "children": [
                                        {
                                            "kind": "styled",
                                            "style": "italic",
                                            "children": [
                                                { "kind": "text", "text": "east" }
                                            ]
                                        }
                                    ]
                                },
                                { "kind": "tag", "name": "quiet" }
                            ],
                            "available": true
                        }
                    ]
                }
            }
            """);
    }

    [Fact]
    public void Write_AnEmptyLabel_PreservesTheOptionWithAnEmptyArray()
    {
        var offer = new Offer(Ordered: false, Options: [new([], Available: true)]);

        AssertWriteEquals(_writer.Write, offer, """
            {
                "offer": {
                    "ordered": false,
                    "options": [
                        {
                            "label": [],
                            "available": true
                        }
                    ]
                }
            }
            """);
    }

    [Fact]
    public void Write_TheSameRequestTwice_ReturnsIndependentMessages()
    {
        var offer = new Offer(Ordered: false, Options: [new([Text("Go east")], Available: true)]);

        var first = _writer.Write(offer);
        var second = _writer.Write(offer);
        first["offer"]!["options"]![0]!["label"]![0]!["text"] = "Changed by the caller.";

        Assert.Equal("Go east", second["offer"]!["options"]![0]!["label"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
