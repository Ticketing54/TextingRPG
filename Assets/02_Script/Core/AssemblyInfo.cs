using System.Runtime.CompilerServices;

// 상태 변경 메서드는 internal이다. 테스트에서만 예외로 접근을 허용한다.
[assembly: InternalsVisibleTo("TextRPG.Core.EditModeTests")]
