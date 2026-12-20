namespace RoseCafe
{
    /// <summary>
    /// 다음 단계에서 손님 AI와 직원 AI가 구현할 연결점. 이번 단계에는 구현체가 없다.
    /// 길은 room.Grid.FindPath, 가구 변화는 room.Changed로 알 수 있다.
    /// </summary>
    public interface ICharacterBrain
    {
        void Enter(CharacterDefinition self, CafeRoom room);
        void Tick(float deltaTime);
        void Exit();
    }
}
