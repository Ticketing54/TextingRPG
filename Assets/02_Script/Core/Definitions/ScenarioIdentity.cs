namespace TextRPG.Core.Definitions
{
    public sealed class ScenarioIdentity
    {
        public ScenarioId Id { get; }

        // 사람이 읽는 이름표. 참조에는 Id를 쓴다.
        public string Key { get; }

        // 작가가 내용을 고칠 때 올리는 버전.
        public int Version { get; }

        // 시나리오 데이터 형식의 버전.
        public int SchemaVersion { get; }

        public ScenarioIdentity(ScenarioId id, string key, int version, int schemaVersion)
        {
            Guard.NotEmpty(id.Value, nameof(id));
            Id = id;
            Key = Guard.NotBlank(key, nameof(key));
            Version = Guard.Positive(version, nameof(version));
            SchemaVersion = Guard.Positive(schemaVersion, nameof(schemaVersion));
        }
    }
}
