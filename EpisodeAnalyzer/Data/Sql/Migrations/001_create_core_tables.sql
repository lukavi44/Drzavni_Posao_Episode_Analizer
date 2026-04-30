IF OBJECT_ID('dbo.Episodes', 'U') IS NULL
BEGIN
    CREATE TABLE Episodes (
        Id INT IDENTITY PRIMARY KEY,
        YoutubeUrl NVARCHAR(1000) NOT NULL,
        Title NVARCHAR(500) NULL,
        FullTranscript NVARCHAR(MAX) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;

IF OBJECT_ID('dbo.FlagDefinitions', 'U') IS NULL
BEGIN
    CREATE TABLE FlagDefinitions (
        Id INT IDENTITY PRIMARY KEY,
        Name NVARCHAR(200) NOT NULL,
        SearchPattern NVARCHAR(500) NOT NULL,
        IsRegex BIT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1
    );
END;

IF OBJECT_ID('dbo.EpisodeFlags', 'U') IS NULL
BEGIN
    CREATE TABLE EpisodeFlags (
        Id INT IDENTITY PRIMARY KEY,
        EpisodeId INT NOT NULL,
        FlagDefinitionId INT NOT NULL,
        MatchedText NVARCHAR(MAX) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_EpisodeFlags_Episodes FOREIGN KEY (EpisodeId) REFERENCES Episodes(Id),
        CONSTRAINT FK_EpisodeFlags_FlagDefinitions FOREIGN KEY (FlagDefinitionId) REFERENCES FlagDefinitions(Id),
        CONSTRAINT UQ_EpisodeFlag UNIQUE (EpisodeId, FlagDefinitionId)
    );
END;
