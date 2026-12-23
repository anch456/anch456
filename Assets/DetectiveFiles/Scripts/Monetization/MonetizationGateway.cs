namespace DetectiveFiles.Monetization
{
    public interface IMonetizationGateway
    {
        bool AdsRemoved { get; }
        bool HasPremiumPack(string packId);
        bool CanOfferRewardedHint { get; }
    }

    /// <summary>
    /// Offline stand-in. Paid services are not connected in the first playable version.
    /// </summary>
    public sealed class OfflineMonetizationGateway : IMonetizationGateway
    {
        public bool AdsRemoved => true;
        public bool CanOfferRewardedHint => false;
        public bool HasPremiumPack(string packId) => false;
    }
}
