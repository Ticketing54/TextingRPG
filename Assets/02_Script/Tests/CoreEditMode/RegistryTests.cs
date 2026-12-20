using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TextRPG.Core.Definitions;

namespace TextRPG.Core.Tests
{
    public class RegistryTests
    {
        private static StatDefinition Stat(string key) =>
            new StatDefinition(new EntityId<StatDefinition>(Guid.NewGuid()), key, key);

        [Test]
        public void Lookup_RegisteredId_ReturnsItem()
        {
            var strength = Stat("strength");
            var registry = new Registry<StatDefinition>(new[] { strength });

            Assert.IsTrue(registry.Contains(strength.Id));
            Assert.IsTrue(registry.TryGet(strength.Id, out var found));
            Assert.AreSame(strength, found);
            Assert.AreSame(strength, registry.GetRequired(strength.Id));
        }

        [Test]
        public void Lookup_MissingOrEmptyId_IsReported()
        {
            var registry = new Registry<StatDefinition>(new[] { Stat("strength") });
            var missing = new EntityId<StatDefinition>(Guid.NewGuid());

            Assert.IsFalse(registry.Contains(missing));
            Assert.IsFalse(registry.TryGet(missing, out var found));
            Assert.IsNull(found);
            var error = Assert.Throws<KeyNotFoundException>(() => registry.GetRequired(missing));
            StringAssert.Contains(missing.ToString(), error.Message);
            Assert.Throws<KeyNotFoundException>(() => registry.GetRequired(default));
        }

        [Test]
        public void Constructor_DuplicateId_IsRejected()
        {
            var strength = Stat("strength");
            var sameId = new StatDefinition(strength.Id, "other", "other");

            Assert.Throws<ArgumentException>(() => new Registry<StatDefinition>(new[] { strength, sameId }));
        }

        [Test]
        public void Constructor_DuplicateKey_IsRejected()
        {
            Assert.Throws<ArgumentException>(
                () => new Registry<StatDefinition>(new[] { Stat("strength"), Stat("strength") }));
        }

        // Key는 대소문자와 공백까지 그대로 비교한다(Ordinal).
        [TestCase("Strength")]
        [TestCase("strength ")]
        public void Constructor_KeyDifferingByCaseOrSpace_IsAccepted(string otherKey)
        {
            var registry = new Registry<StatDefinition>(new[] { Stat("strength"), Stat(otherKey) });

            Assert.AreEqual(2, registry.GetAll().Count);
        }

        [Test]
        public void Constructor_EmptyIdOrNull_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new Registry<FakeItem>(new[] { new FakeItem() }));
            Assert.Throws<ArgumentException>(() => new Registry<StatDefinition>(new StatDefinition[] { null }));
            Assert.Throws<ArgumentNullException>(() => new Registry<StatDefinition>(null));
        }

        [Test]
        public void GetAll_KeepsOrder_AndIgnoresLaterSourceChanges()
        {
            var first = Stat("first");
            var second = Stat("second");
            var source = new List<StatDefinition> { first, second };
            var registry = new Registry<StatDefinition>(source);

            source.Clear();

            CollectionAssert.AreEqual(new[] { first, second }, registry.GetAll());
        }

        [Test]
        public void GetAll_Result_CannotBeModified()
        {
            var registry = new Registry<StatDefinition>(new[] { Stat("strength") });
            var exposed = registry.GetAll() as IList<StatDefinition>;

            Assert.IsNotNull(exposed);
            Assert.Throws<NotSupportedException>(() => exposed.Add(Stat("other")));
            Assert.Throws<NotSupportedException>(() => exposed[0] = Stat("other"));
            Assert.AreEqual("strength", registry.GetAll().Single().Key);
        }

        private class FakeItem : IIdentifiable<FakeItem>
        {
            public EntityId<FakeItem> Id => default;
            public string Key => "fake";
        }
    }
}
