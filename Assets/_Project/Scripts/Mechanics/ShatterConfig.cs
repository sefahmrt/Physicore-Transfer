using UnityEngine;

[CreateAssetMenu(fileName = "DefaultShatterConfig", menuName = "Puzzy/Shatter Config")]
public class ShatterConfig : ScriptableObject
{
    [Header("Pieces")]
    [Tooltip("Kirilma aninda etrafa sacilacak maksimum parca sayisi.")]
    public int maxPieces = 12;
    [Tooltip("Olusan kirik parcalarin boyut carpani (1 = normal, 0.5 = yari boyut, 2 = iki kat buyuk).")]
    [Range(0.01f, 3f)] public float pieceScaleMultiplier = 1f;
    [Tooltip("Ortalama bir kirik parcanin fiziksel kutlesi (kg). Hacim bazli kutle aciksa buyuk parcalar bundan agir, kucukler hafif olur.")]
    [Min(0.01f)] public float pieceMass = 0.25f;
    [Tooltip("Aktifken her parcanin kutlesi hacmiyle orantili olur (buyuk parca agir, kucuk parca hafif).")]
    public bool useVolumeBasedMass = true;
    [Tooltip("Aktifken kirik parcalar oyuncunun karakter kontrolcusuyle carpisip takilma yapmaz.")]
    public bool disableCollisionWithPlayer = true;
    [Tooltip("Aktifken kirik parcalar sahnedeki diger kutulara veya birbirine carpip onlari itmez; sadece zemin ve duvarlarla carpisir.")]
    public bool ignoreDynamicRigidbodies = true;

    [Header("Explosion")]
    [Tooltip("Carpma noktasindan parcalara uygulanan disari firlatma hizi (m/sn). Uzaktaki parcalar daha yavas, kucuk parcalar biraz daha hizli firlar.")]
    public float explosionForce = 1.6f;
    [Tooltip("Patlama kuvvetinin etkili olacagi yaricap (metre). Bu mesafede hiz minimuma duser.")]
    public float explosionRadius = 1.8f;
    [Tooltip("Parcalarin yukari dogru sicrama egilimi.")]
    public float upwardModifier = 0.25f;
    [Tooltip("Parcalarin havada donme (tork) hizi carpani.")]
    public float torqueMultiplier = 0.6f;
    [Tooltip("Parcalar arasindaki rastgele hiz farki (0 = hepsi ayni, 0.3 = +-%30).")]
    [Range(0f, 0.8f)] public float speedVariation = 0.25f;
    [Tooltip("Kirilan nesne hareket halindeyse (Rigidbody) parcalar bu hizin ne kadarini devralir (0 = hic, 1 = tamami).")]
    [Range(0f, 1f)] public float inheritVelocity = 0.8f;

    [Header("Surface")]
    [Tooltip("Parcalarin yere carpinca ziplama miktari (0 = hic, 1 = tam sekme).")]
    [Range(0f, 1f)] public float bounciness = 0.2f;
    [Tooltip("Parcalarin surtunmesi. Dusukse kayar, yuksekse hemen durur.")]
    [Range(0f, 1f)] public float friction = 0.6f;

    [Header("Lifetime")]
    [Tooltip("Kirik parcalarin tamamen silinmeden once sahnede kalma suresi (saniye).")]
    public float pieceLifetime = 1.4f;
    [Tooltip("Omrunun sonunda parcalarin kuculerek kaybolma animasyonu suresi (saniye).")]
    public float shrinkDuration = 0.4f;
}
