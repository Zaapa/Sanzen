using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-345: i messaggi dell'albero della classe. Il client chiede lo sblocco di un nodo (<see cref="ClassNodeRequest"/>), l'ospite risponde
/// (<see cref="ClassNodeAnswer"/>, col motivo se è un no) e manda le classi nuove con <see cref="ProgressUpdate"/>; il personaggio che
/// arriva le porta in <see cref="NetCharacter.Classes"/>.
/// </summary>
public sealed class ClassTreeMessagesTests
{
    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");

    [Fact]
    public void TheRequest_GoesAndComesBack_AndOneWithoutClassOrNodeIsNotRead()
    {
        var request = new ClassNodeRequest("warrior", "tough_skin");

        Assert.Equal(request, ClassNodeRequest.FromBytes(request.ToBytes()));
        Assert.Equal(ClassNodeRequest.TypeId, request.ToBytes()[0]);
        Assert.Null(ClassNodeRequest.FromBytes(new ClassNodeRequest("warrior", string.Empty).ToBytes()));
        Assert.Null(ClassNodeRequest.FromBytes(new ClassNodeRequest(string.Empty, "tough_skin").ToBytes()));
        Assert.Null(ClassNodeRequest.FromBytes([ClassNodeRequest.TypeId, (byte)'{']));
    }

    [Fact]
    public void TheAnswer_CarriesTheReasonAndTheNodeItSpeaksOf()
    {
        var no = new ClassNodeAnswer("warrior", "iron_will", "class_tree_requires", "tough_skin");
        var yes = new ClassNodeAnswer("warrior", "tough_skin", null, null);

        Assert.Equal(no, ClassNodeAnswer.FromBytes(no.ToBytes()));
        Assert.Equal(yes, ClassNodeAnswer.FromBytes(yes.ToBytes()));
        Assert.Null(ClassNodeAnswer.FromBytes(no.ToBytes()[..1]));
    }

    [Fact]
    public void TheProgress_CarriesTheClasses()
    {
        var update = new ProgressUpdate(Aiko, 1, 0, 0, [new NetClassStanding("warrior", 2, [new NetUnlockedNode("tough_skin", 1)])]);

        var read = ProgressUpdate.FromBytes(update.ToBytes());

        var standing = Assert.Single(read!.Classes!);
        Assert.Equal(("warrior", 2), (standing.Class, standing.Points));
        Assert.Equal([new NetUnlockedNode("tough_skin", 1)], standing.Unlocked);
    }

    [Fact]
    public void TheNewTypeNumbers_AreNotUsedByOtherMessages()
    {
        var others = typeof(NetMessage).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(NetMessage).Namespace && type != typeof(ClassNodeRequest) && type != typeof(ClassNodeAnswer))
            .Select(type => type.GetField("TypeId"))
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(byte))
            .Select(field => (byte)field!.GetRawConstantValue()!)
            .ToList();

        Assert.DoesNotContain(ClassNodeRequest.TypeId, others);
        Assert.DoesNotContain(ClassNodeAnswer.TypeId, others);
        Assert.NotEqual(ClassNodeRequest.TypeId, ClassNodeAnswer.TypeId);
    }
}
