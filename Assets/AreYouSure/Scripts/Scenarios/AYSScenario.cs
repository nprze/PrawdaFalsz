using System;
using System.Collections.Generic;
using System.Linq;

namespace AreYouSure
{
    public enum Source { Phone, Computer, TV, Radio, Newspaper, Window }

    [Serializable] public sealed class Fragment
    {
        public string text;
        public string fact;
        public string asset;
        public bool Visual => !string.IsNullOrEmpty(asset);
    }
    [Serializable] public sealed class Story
    {
        public string id, title, source, date;
        public AYSMaterialClassification credibility;
        public AYSArticleLength length;
        public string summary;
        public Source[] compatible;
        public Fragment[] fragments;
    }
    [Serializable] public sealed class ScenarioData
    {
        public string id, name;
        public Story opening;
        public Story[] keyEvidence, supporting, filler;
        public AYSSocialFeed Feed;
    }
    [Serializable] public sealed class StorySlot
    {
        public Source source;
        public int slot;
        public string story;
        [NonSerialized] public Story content;
    }
    [Serializable] public sealed class EvidenceRecord
    {
        public string id, scenarioId, sourceId, materialId, fragment, type, factId, asset;
    }
    [Serializable] public sealed class ArticleReadingSummary
    {
        public string title, summary;
        public double seconds;
    }

    public sealed class ScenarioRound
    {
        public readonly ScenarioData data;
        public readonly int seed;
        public readonly Source openingSource;
        public readonly List<StorySlot> slots = new();
        public readonly List<EvidenceRecord> evidence = new();
        public readonly HashSet<Source> visited = new();
        public readonly HashSet<string> opened = new();
        readonly System.Random random;

        public ScenarioRound(ScenarioData data, int seed)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.seed = seed;
            random = new(seed);
            var layout = new List<StorySlot>();
            foreach (Source source in Enum.GetValues(typeof(Source)))
                for (int i = 0; i < 3; i++)
                    layout.Add(new StorySlot { source = source, slot = i });
            var critical = new[] { data.opening }.Concat(data.keyEvidence).ToArray();
            if (!AssignMandatory(layout,critical,0,new HashSet<Source>()))
                throw new InvalidOperationException("Brak poprawnego rozkładu wszystkich kluczowych materiałów.");
            openingSource = layout.Single(p => p.content == data.opening).source;
            foreach (var story in data.supporting)
            {
                var compatible = layout.Where(p => p.content == null && story.compatible.Contains(p.source)).ToArray();
                if (compatible.Length > 0) Put(compatible[random.Next(compatible.Length)],story);
            }
            var used = new Dictionary<Source,HashSet<string>>();
            foreach (var slot in layout)
            {
                if (!used.ContainsKey(slot.source)) used[slot.source] = new();
                if (slot.content != null) { used[slot.source].Add(slot.story); continue; }
                var choices = data.filler.Where(p => p.compatible.Contains(slot.source) && !used[slot.source].Contains(p.id)).ToArray();
                if (choices.Length == 0) choices = data.filler.Where(p => p.compatible.Contains(slot.source)).ToArray();
                if (choices.Length == 0) throw new InvalidOperationException("Brak wypełniacza dla " + slot.source);
                Put(slot,choices[random.Next(choices.Length)]);
                used[slot.source].Add(slot.story);
            }
            slots.AddRange(layout);
            Note(openingSource,data.opening);
        }

        bool AssignMandatory(List<StorySlot> layout, Story[] stories, int index, HashSet<Source> used)
        {
            if (index == stories.Length) return true;
            var story = stories[index];
            var choices = layout.Where(p => p.content == null && !used.Contains(p.source) && story.compatible.Contains(p.source))
                                .OrderBy(_ => random.Next()).ToArray();
            foreach (var choice in choices)
            {
                Put(choice,story);
                used.Add(choice.source);
                if (AssignMandatory(layout,stories,index+1,used)) return true;
                used.Remove(choice.source);
                Put(choice,null);
            }
            return false;
        }

        static void Put(StorySlot p, Story story) { p.content = story; p.story = story?.id; }
        public Story Get(Source source,int slot) => slots.Single(p => p.source==source && p.slot==slot).content;
        public void Note(Source source,Story s)
        {
            visited.Add(source);
            opened.Add(source + "/" + s.id);
        }
        public string EvidenceId(Source source,Story story,int part) => $"{source}:{story.id}:{part}";
        public bool Contains(Source source,Story story,int part) => evidence.Any(e=>e.id==EvidenceId(source,story,part));
        public void Toggle(Source source,Story story,int part)
        {
            if (part<0 || part>=story.fragments.Length || !slots.Any(s=>s.source==source && s.content==story)) return;
            string id=EvidenceId(source,story,part);
            int previous=evidence.FindIndex(x=>x.id==id);
            if(previous>=0){ evidence.RemoveAt(previous); return; }
            var f=story.fragments[part];
            evidence.Add(new EvidenceRecord { id=id, scenarioId=data.id, sourceId=source.ToString(), materialId=story.id,
                fragment=f.text, type=f.Visual?"kadr":"tekst", factId=f.fact, asset=f.asset });
        }
        public void Remove(string id)
        {
            evidence.RemoveAll(x=>x.id==id);
        }
    }
}
