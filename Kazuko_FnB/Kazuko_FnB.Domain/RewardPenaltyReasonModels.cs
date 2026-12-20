namespace Kazuko_FnB.Domain
{
    /// <summary>Một lý do thưởng phạt (DLYDOTHUONGPHAT); danh sách phẳng, không phân cấp.</summary>
    public sealed class RewardPenaltyReasonRow
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Note { get; set; }
    }
}
