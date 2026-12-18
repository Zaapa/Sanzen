using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-345: due progressi con gli stessi numeri sono uguali anche se il libro delle classi è un altro oggetto, e senza libro
// valgono quanto il libro vuoto; cambia uno dei numeri (punti, nodi, costo pagato) e non lo sono più.
public class CharacterProgressEqualityTests
{
    private static readonly ClassId Warrior = new("x_warrior");
    private static readonly ClassId Archer = new("x_archer");
    private static readonly ClassNodeId Tough = new("x_tough");
    private static readonly ClassNodeId Leap = new("x_leap");

    private static ClassBook Book(int points, params UnlockedNode[] unlocked) =>
        ClassBook.Empty.With(Archer, new ClassStanding(1, [])).With(Warrior, new ClassStanding(points, unlocked));

    [Fact]
    public void Same_numbers_in_different_books_are_equal()
    {
        var one = new CharacterProgress(2, 125, 10, Book(3, new UnlockedNode(Tough, 1), new UnlockedNode(Leap, 2)));
        var other = new CharacterProgress(2, 125, 10, Book(3, new UnlockedNode(Leap, 2), new UnlockedNode(Tough, 1)));

        Assert.Equal(one, other);
        Assert.True(one == other);
        Assert.Equal(one.GetHashCode(), other.GetHashCode());
    }

    [Fact]
    public void No_book_is_the_empty_book()
    {
        var bare = new CharacterProgress(2, 125);
        var empty = new CharacterProgress(2, 125, 0, ClassBook.Empty.With(Warrior, ClassStanding.None));

        Assert.Equal(bare, empty);
        Assert.Equal(bare.GetHashCode(), empty.GetHashCode());
    }

    [Fact]
    public void Different_class_numbers_are_not_equal()
    {
        var progress = new CharacterProgress(2, 125, 0, Book(3, new UnlockedNode(Tough, 1)));

        Assert.NotEqual(progress, progress with { Classes = Book(2, new UnlockedNode(Tough, 1)) });
        Assert.NotEqual(progress, progress with { Classes = Book(3, new UnlockedNode(Tough, 2)) });
        Assert.NotEqual(progress, progress with { Classes = Book(3, new UnlockedNode(Leap, 1)) });
        Assert.NotEqual(progress, progress with { Classes = Book(3) });
        Assert.NotEqual(progress, new CharacterProgress(2, 125));
        Assert.True(progress != new CharacterProgress(3, 125, 0, Book(3, new UnlockedNode(Tough, 1))));
    }
}
