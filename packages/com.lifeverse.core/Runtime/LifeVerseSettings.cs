using UnityEngine;

namespace LifeVerseHub
{
    /// <summary>
    /// Cấu hình SDK của một game. Tạo bằng menu Assets > Create > LifeVerse > Settings,
    /// đặt tên file là LifeVerseSettings và để trong một thư mục Resources.
    /// Không có thông tin bí mật nào ở đây, đưa lên repo được.
    /// </summary>
    [CreateAssetMenu(menuName = "LifeVerse/Settings", fileName = "LifeVerseSettings")]
    public sealed class LifeVerseSettings : ScriptableObject
    {
        [Tooltip("Mã game, giống gameId trong contract. Ví dụ: comtam")]
        [SerializeField] private string gameId;
        [Tooltip("File contract của game, chép từ lifeverse-sdk/contracts/games/<gameId>/")]
        [SerializeField] private TextAsset contract;
        [Tooltip("Mock: server giả trên máy. Online: server thật")]
        [SerializeField] private ConnectionMode mode = ConnectionMode.Mock;

        [Header("Online")]
        [Tooltip("Địa chỉ server staging hoặc production")]
        [SerializeField] private string serverUrl;
        [Tooltip("Sandbox: dữ liệu thử. Production: dữ liệu thật của người chơi")]
        [SerializeField] private DataEnvironment environment = DataEnvironment.Sandbox;
        [SerializeField] private string sandboxClientId;
        [SerializeField] private string productionClientId;

        [Header("Mock")]
        [Tooltip("Trạng thái sở hữu mà server giả trả về, để thử các tính năng bị khóa")]
        [SerializeField] private OwnershipState mockOwnership = OwnershipState.Free;

        public string GameId => gameId;
        public TextAsset Contract => contract;
        public ConnectionMode Mode => mode;
        public string ServerUrl => serverUrl;
        public DataEnvironment Environment => environment;
        public string ClientId => environment == DataEnvironment.Production ? productionClientId : sandboxClientId;
        public OwnershipState MockOwnership => mockOwnership;
    }

    public enum ConnectionMode { Mock, Online }

    public enum DataEnvironment { Sandbox, Production }
}
