IF NOT EXISTS (SELECT 1 FROM FlagDefinitions)
BEGIN
    INSERT INTO FlagDefinitions (Name, SearchPattern, IsRegex, IsActive) VALUES
    ('Mirkec', '\b(mirkec|ceme[sš]|prvi poslovođa|bosna lijek)\b', 1, 1),
    ('Marjanovic', 'marjanovic', 0, 1),
    ('Gajdobra', '\bgajdobr\w*\b', 1, 1);
END;
