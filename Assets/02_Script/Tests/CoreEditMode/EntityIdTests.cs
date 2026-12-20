using System;
using System.Collections.Generic;
using NUnit.Framework;
using TextRPG.Core.Definitions;

namespace TextRPG.Core.Tests
{
    public class EntityIdTests
    {
        private static readonly Guid GuidA = new Guid("11111111-1111-1111-1111-111111111111");
        private static readonly Guid GuidB = new Guid("22222222-2222-2222-2222-222222222222");

        [Test]
        public void EntityId_SameGuid_IsEqualAndSharesHash()
        {
            var first = new EntityId<StatDefinition>(GuidA);
            var second = new EntityId<StatDefinition>(GuidA);

            Assert.IsTrue(first == second);
            Assert.IsTrue(first.Equals((object)second));
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
            Assert.AreEqual(1, new HashSet<EntityId<StatDefinition>> { first, second }.Count);
        }

        [Test]
        public void EntityId_DifferentGuid_IsNotEqual()
        {
            Assert.IsTrue(new EntityId<StatDefinition>(GuidA) != new EntityId<StatDefinition>(GuidB));
        }

        // 서로 다른 종류의 ID는 대입이나 == 비교가 컴파일되지 않는다. object로 비교해도 같지 않아야 한다.
        [Test]
        public void EntityId_SameGuidOfDifferentEntityType_IsNotEqual()
        {
            object statId = new EntityId<StatDefinition>(GuidA);
            object presetId = new EntityId<CharacterPresetDefinition>(GuidA);

            Assert.IsFalse(statId.Equals(presetId));
        }

        [Test]
        public void EntityId_EmptyGuid_IsRejected_AndDefaultIsEmpty()
        {
            Assert.Throws<ArgumentException>(() => new EntityId<StatDefinition>(Guid.Empty));
            Assert.IsTrue(default(EntityId<StatDefinition>).IsEmpty);
            Assert.IsFalse(new EntityId<StatDefinition>(GuidA).IsEmpty);
        }

        [Test]
        public void ScenarioId_HasValueEquality_AndRejectsEmpty()
        {
            Assert.IsTrue(new ScenarioId(GuidA) == new ScenarioId(GuidA));
            Assert.IsTrue(new ScenarioId(GuidA) != new ScenarioId(GuidB));
            Assert.AreEqual(new ScenarioId(GuidA).GetHashCode(), new ScenarioId(GuidA).GetHashCode());
            Assert.Throws<ArgumentException>(() => new ScenarioId(Guid.Empty));
            Assert.IsTrue(default(ScenarioId).IsEmpty);
        }

        [Test]
        public void PlaythroughId_HasValueEquality_RejectsEmpty_AndNewIsUnique()
        {
            Assert.IsTrue(new PlaythroughId(GuidA) == new PlaythroughId(GuidA));
            Assert.IsTrue(new PlaythroughId(GuidA) != new PlaythroughId(GuidB));
            Assert.AreEqual(new PlaythroughId(GuidA).GetHashCode(), new PlaythroughId(GuidA).GetHashCode());
            Assert.Throws<ArgumentException>(() => new PlaythroughId(Guid.Empty));
            Assert.IsTrue(default(PlaythroughId).IsEmpty);
            Assert.IsTrue(PlaythroughId.New() != PlaythroughId.New());
        }
    }
}
