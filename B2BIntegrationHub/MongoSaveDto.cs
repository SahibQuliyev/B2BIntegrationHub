namespace B2BIntegrationHub;

public record MongoSaveDto(int ProcessedCount, long Matched)
{
    public long Inserted => ProcessedCount - Matched;
}
