using Lucene.Net.Index;
using Lucene.Net.Queries;
using Lucene.Net.Queries.Function;
using Lucene.Net.Queries.Function.ValueSources;
using Lucene.Net.Search;

namespace Bk.Termdat.Infrastructure.Search;

// All exact matches are equally close to the search phrase. With the Lucene score, an entry matching in two fields
// or in a shorter field would rank before an exact match that is available in more languages.
internal sealed class ExactMatchScoreQuery : CustomScoreQuery
{
    public ExactMatchScoreQuery(Query searchQuery, Query exactMatchQuery)
        : base(searchQuery, new FunctionQuery(new QueryValueSource(exactMatchQuery, 0f)))
    {
    }

    protected override CustomScoreProvider GetCustomScoreProvider(AtomicReaderContext context)
    {
        return new ExactMatchScoreProvider(context);
    }

    private sealed class ExactMatchScoreProvider : CustomScoreProvider
    {
        private const float ExactMatchScore = 1f;

        public ExactMatchScoreProvider(AtomicReaderContext context)
            : base(context)
        {
        }

        public override float CustomScore(int doc, float subQueryScore, float valSrcScore)
        {
            return valSrcScore > 0 ? ExactMatchScore : subQueryScore;
        }
    }
}
