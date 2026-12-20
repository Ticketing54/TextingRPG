namespace TextRPG.Core.Definitions
{
    // 플레이어에게 보여 줄 시나리오 소개 정보.
    public sealed class ScenarioMetadata
    {
        public string Title { get; }

        public ScenarioMetadata(string title)
        {
            Title = Guard.NotBlank(title, nameof(title));
        }
    }
}
