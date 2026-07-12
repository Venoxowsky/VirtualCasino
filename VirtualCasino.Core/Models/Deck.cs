using System.Security.Cryptography;

namespace VirtualCasino.Core.Models
{
    public class Deck
    {
        private readonly List<Card> _cards = new();

        public int Remaining => _cards.Count;

        public Deck(int numberOfDecks = 1)
        {
            for (int d = 0; d < numberOfDecks; d++)
                foreach (Suit suit in Enum.GetValues<Suit>())
                    foreach (Rank rank in Enum.GetValues<Rank>())
                        _cards.Add(new Card(suit, rank));

            Shuffle();
        }

        public void Shuffle()
        {
            for (int i = _cards.Count - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
            }
        }

        public Card Draw()
        {
            if (_cards.Count == 0)
                throw new InvalidOperationException("Talia jest pusta!");

            var card = _cards[^1];
            _cards.RemoveAt(_cards.Count - 1);
            return card;
        }

        public Card DrawFaceDown()
        {
            var card = Draw();
            card.IsFaceDown = true;
            return card;
        }
    }
}