using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace TextRPG.Core.Tests
{
    public class CoreAssemblyTests
    {
        private const string CoreAssemblyName = "TextRPG.Core";

        [Test]
        public void CoreType_IsUsableFromTests()
        {
            Assert.AreEqual(CoreAssemblyName, typeof(RiskLevel).Assembly.GetName().Name);
            CollectionAssert.AreEqual(
                new[] { RiskLevel.Safe, RiskLevel.Dangerous, RiskLevel.Reckless },
                Enum.GetValues(typeof(RiskLevel)));
        }

        // asmdef 설정 기준 검사. 코드에서 아직 쓰지 않더라도 참조가 열려 있으면 실패한다.
        // 에디터는 설치된 빌드 모듈의 DLL(Unity.Android.* 등)을 모든 어셈블리에 자동으로 넣으므로
        // 게임 빌드(Player) 기준으로 본다. 에디터에서 실제로 쓴 참조는 아래 테스트가 검사한다.
        [Test]
        public void CoreAssembly_CanReferenceOnlyDotNetLibraries()
        {
            var core = CompilationPipeline.GetAssemblies(AssembliesType.Player)
                .Single(a => a.name == CoreAssemblyName);

            CollectionAssert.IsEmpty(
                core.assemblyReferences.Select(a => a.name), "Core는 다른 어셈블리를 참조하면 안 된다.");
            CollectionAssert.IsEmpty(
                core.allReferences.Select(Path.GetFileNameWithoutExtension).Where(name => !IsDotNetLibrary(name)),
                "Core에서 Unity 또는 외부 라이브러리를 참조할 수 있다.");
        }

        // 컴파일된 결과 기준 검사.
        [Test]
        public void CoreAssembly_UsesOnlyDotNetLibraries()
        {
            var used = typeof(RiskLevel).Assembly.GetReferencedAssemblies().Select(a => a.Name);

            CollectionAssert.IsEmpty(used.Where(name => !IsDotNetLibrary(name)));
        }

        private static bool IsDotNetLibrary(string name) =>
            name == "mscorlib" || name == "netstandard" || name == "System" ||
            name.StartsWith("System.") || name.StartsWith("Microsoft.");
    }
}
