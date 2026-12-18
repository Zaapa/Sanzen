using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-347: l'ospite dice al client che la run del suo personaggio è finita, con la classe, i punti e se è morto; i punti nuovi arrivano come
/// sempre col progresso. Il messaggio ha un numero di tipo suo.
/// </summary>
public class ClassRunNoticeTests
{
    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");

    [Fact]
    public void TheNotice_TravelsAndComesBackTheSame()
    {
        var exit = new ClassRunNotice(Aiko, "archer", 3, false);
        var death = new ClassRunNotice(Aiko, "warrior", 1, true);

        Assert.Equal(exit, ClassRunNotice.FromBytes(exit.ToBytes()));
        Assert.Equal(death, ClassRunNotice.FromBytes(death.ToBytes()));
        Assert.Null(ClassRunNotice.FromBytes(exit.ToBytes()[..1]));
        Assert.Null(ClassRunNotice.FromBytes(null));
    }

    [Fact]
    public void TheTypeNumber_IsNotUsedByOtherMessages()
    {
        var others = typeof(NetMessage).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(NetMessage).Namespace && type != typeof(ClassRunNotice))
            .Select(type => type.GetField("TypeId"))
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(byte))
            .Select(field => (byte)field!.GetRawConstantValue()!)
            .ToList();

        Assert.DoesNotContain(ClassRunNotice.TypeId, others);
    }
}
