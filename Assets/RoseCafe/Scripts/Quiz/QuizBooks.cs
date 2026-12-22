using System.Collections.Generic;
using System.Linq;

namespace RoseCafe.Quiz
{
    /// <summary>단골 후보 한 명: 선호 장르(pref)의 책 이야기를 한다. answer는 Project 1에서 처음 묻던 책.</summary>
    public class Candidate
    {
        public readonly int id;
        public readonly string name, job, pref, answer;
        public Candidate(int id, string name, string job, string pref, string answer) { this.id = id; this.name = name; this.job = job; this.pref = pref; this.answer = answer; }
    }

    /// <summary>단골 후보 한 명과 쌓은 기록: 책 추천을 맞힌 횟수와 맞힌 책. CourtNeed번 맞히면 단골이 된다.</summary>
    [System.Serializable]
    public class Court
    {
        public int id, hits;
        public List<string> books = new List<string>();
    }

    public static partial class QuizData
    {
        // 생성된 QuizData.cs의 필드를 쓰므로 처음 쓸 때 만든다 (partial 클래스의 정적 필드는 초기화 순서가 정해져 있지 않다)
        static (string title, string genre)[] books;
        static Dictionary<string, string> genreOf;
        static Dictionary<string, string[]> pool;

        /// <summary>모든 책 (장르 순서, 장르 안에서는 목록 순서). 웹의 BOOKS와 같은 순서다.</summary>
        public static (string title, string genre)[] Books => books ??= BooksByGenre.SelectMany(g => g.titles.Select(t => (t, g.genre))).ToArray();
        public static string GenreOf(string title) => title != null && (genreOf ??= Books.ToDictionary(b => b.title, b => b.genre)).TryGetValue(title, out var g) ? g : null;
        public static string[] Pool(string genre) => (pool ??= BooksByGenre.ToDictionary(g => g.genre, g => g.titles))[genre];
        public static Candidate FindCandidate(int id) => Candidates.FirstOrDefault(c => c.id == id);
    }
}
