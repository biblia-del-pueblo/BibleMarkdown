namespace BibleMarkdown;

// Mapping verses from one versification to another: every versification is mapped to KJV (English), and from KJV to another one; going from one to another passes
// through KJV. Two sources of rules:
//  - SWORD (SwordMappings.cs): its rules for NRSV, Synodal, Vulg, Calvin, DarbyFr and Segond, which map them to KJV;
//  - Paratext (ParatextMappings.cs): where the English verses are in the Original (Hebrew) versification, for the versifications that follow it. SWORD has no rules for
//    these (MT, Leningrad, German, Luther, Catholic, Catholic2). Their verse counts are those of Original (as the tables show: MT and Leningrad are the same, German and Luther
//    differ in 2 chapters, Catholic in 16).
// Nothing is known for the others (LXX, Orthodox ...): they keep their numbers. KJV and KJVA are the same in the canon.
public sealed partial class SwordVersification
{
	/// <summary>The versifications that number their verses as Original (the Hebrew text) does, which the rules of Paratext map to English.</summary>
	static readonly HashSet<string> OriginalFamily = new(StringComparer.OrdinalIgnoreCase) { "MT", "Leningrad", "German", "Luther", "Catholic", "Catholic2" };

	/// <summary>Whether the verses are numbered as in Original, so that the rules of Paratext map them (see <see cref="ToKjv"/>).</summary>
	public bool FollowsOriginal => OriginalFamily.Contains(Name);

	/// <summary>The rules of this versification by book number, each as 7 numbers (see SwordMappings.cs), in the order of the file; null when SWORD has none for it.</summary>
	Dictionary<int, List<int[]>>? Rules => (rulesLazy ??= new(LoadRules)).Value;
	Lazy<Dictionary<int, List<int[]>>?>? rulesLazy;

	Dictionary<int, List<int[]>>? LoadRules()
	{
		if (!MappingRules.TryGetValue(Name, out var flat)) return null;
		var byBook = new Dictionary<int, List<int[]>>();
		for (int i = 0; i + 6 < flat.Length; i += 7)
		{
			int index = flat[i];
			if (index < 1 || index > Books.Count) continue;
			var number = Books[index - 1].Number;
			if (!byBook.TryGetValue(number, out var list)) byBook[number] = list = new List<int[]>();
			list.Add(flat[i..(i + 7)]);
		}
		return byBook;
	}

	/// <summary>Whether SWORD has rules that map this versification to KJV.</summary>
	public bool HasMappingRules => MappingRules.ContainsKey(Name);

	// The rules of Paratext by book number: (chapter, first verse, last verse) in English, then in Original (last verse: the first when it is one verse).
	static Dictionary<int, List<(int EnglishChapter, int English1, int English2, int OriginalChapter, int Original1, int Original2)>>? originalRules;
	static Dictionary<int, List<(int EnglishChapter, int English1, int English2, int OriginalChapter, int Original1, int Original2)>> OriginalRules => originalRules ??= LoadOriginalRules();

	static Dictionary<int, List<(int, int, int, int, int, int)>> LoadOriginalRules()
	{
		var byBook = new Dictionary<int, List<(int, int, int, int, int, int)>>();
		for (int i = 0; i + 6 < EnglishToOriginalRules.Length; i += 7)
		{
			var r = EnglishToOriginalRules[i..(i + 7)];
			if (!byBook.TryGetValue(r[0], out var list)) byBook[r[0]] = list = new();
			list.Add((r[1], r[2], Math.Max(r[2], r[3]), r[4], r[5], Math.Max(r[5], r[6])));
		}
		return byBook;
	}

	/// <summary>The chapter and verse in Original of a verse of English Bibles; a verse that no rule is for has the same number.</summary>
	static (int Chapter, int Verse) EnglishToOriginal(int book, int chapter, int verse)
	{
		if (OriginalRules.TryGetValue(book, out var list))
			foreach (var r in list)
				if (r.EnglishChapter == chapter && verse >= r.English1 && verse <= r.English2)
					return (r.OriginalChapter, r.Original1 + Math.Min(verse - r.English1, r.Original2 - r.Original1));
		return (chapter, verse);
	}

	/// <summary>The chapter and verse in English Bibles of a verse of Original (the opposite of <see cref="EnglishToOriginal"/>). Verse 0 is what English counts as a heading.</summary>
	static (int Chapter, int Verse) OriginalToEnglish(int book, int chapter, int verse)
	{
		if (OriginalRules.TryGetValue(book, out var list))
			foreach (var r in list)
				if (r.OriginalChapter == chapter && verse >= r.Original1 && verse <= r.Original2)
					return (r.EnglishChapter, r.English1 + Math.Min(verse - r.Original1, r.English2 - r.English1));
		return (chapter, verse);
	}

	/// <summary>
	/// The chapter and verse in KJV of a verse of this versification (<paramref name="book"/> is the number of the book, 1 to 66 for the canon). Verse 0 is the heading of a
	/// chapter: what KJV does not count as a verse. A verse that no rule is for keeps its number.
	/// </summary>
	public (int Chapter, int Verse) ToKjv(int book, int chapter, int verse)
	{
		if (Rules is { } all)
		{
			if (!all.TryGetValue(book, out var list)) return (chapter, verse);
			for (int i = list.Count - 1; i >= 0; i--)
			{
				var m = list[i];
				if (m[1] < chapter) return (chapter, verse); // no rule for this chapter
				if (m[1] == chapter && m[2] <= verse)
				{
					if (m[2] == verse || m[3] >= verse) return (m[4], m[5]); // the verse of the rule, or one of its range
					return (m[4], verse + (Math.Max(m[6], m[5]) - Math.Max(m[3], m[2]))); // after it: shifted as the rule is
				}
			}
			return (chapter, verse);
		}
		return FollowsOriginal ? OriginalToEnglish(book, chapter, verse) : (chapter, verse);
	}

	/// <summary>The chapter and verse of this versification of a verse of KJV (the opposite of <see cref="ToKjv"/>); 0 is its heading, which KJV does not count as a verse.</summary>
	public (int Chapter, int Verse) FromKjv(int book, int chapter, int verse)
	{
		if (Rules is { } all)
		{
			if (!all.TryGetValue(book, out var list)) return (chapter, verse);
			int[]? nearest = null;
			foreach (var m in list)
			{
				if (m[4] != chapter || m[5] > verse) continue;
				if (m[5] == verse || m[6] >= verse) return (m[1], m[2]);
				// the rules can have the same verse more than once: the last one that is before it
				if (nearest == null || Math.Max(nearest[5], nearest[6]) <= Math.Max(m[5], m[6])) nearest = m;
			}
			if (nearest == null) return (chapter, verse);
			return (nearest[1], verse + (Math.Max(nearest[3], nearest[2]) - Math.Max(nearest[6], nearest[5])));
		}
		return FollowsOriginal ? EnglishToOriginal(book, chapter, verse) : (chapter, verse);
	}
}
