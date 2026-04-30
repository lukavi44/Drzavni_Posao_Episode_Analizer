IF COL_LENGTH('dbo.EpisodeFlags', 'OccurrenceCount') IS NULL
BEGIN
    ALTER TABLE dbo.EpisodeFlags
    ADD OccurrenceCount INT NOT NULL CONSTRAINT DF_EpisodeFlags_OccurrenceCount DEFAULT (1);
END;
