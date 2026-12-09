using UnityEngine;

public enum ObjectPropertyType
{
    None,
    SpeedBoost,
    JumpPad,
    Slippery,
    Fragile,
    Water
}

[CreateAssetMenu(fileName = "NewPropertyDefinition", menuName = "Puzzy/Property Definition")]
public class PropertyDefinition : ScriptableObject
{
    [Tooltip("Ozelligin oyun icindeki davranis turu.")]
    public ObjectPropertyType propertyType;
    [Tooltip("Arayuzde oyuncuya gosterilecek ozellik adi.")]
    public string displayName;
    [Tooltip("Nesne ve silah cekirdeginde kullanilacak temsil rengi.")]
    public Color propertyColor = Color.white;
    [Tooltip("Ozellik uygulandiginda collider uzerine atanacak fizik materyali.")]
    public PhysicsMaterial physicsMaterial;
    [Tooltip("Speed Boost veya Jump Pad gibi etkilerin guc katsayisi.")]
    public float effectStrength = 15f;
    [Tooltip("Fragile (kirilgan) nesnenin parcalanmasi icin gereken minimum carpma hizi.")]
    public float breakImpactVelocity = 6f;
    [Tooltip("Kirilma aninda olusturulacak efekt veya parcalanma prefab objesi.")]
    public GameObject breakEffectPrefab;

    [Header("Water Settings")]
    [Tooltip("Su icindeki nesnelere uygulanan yukari yonlu kaldirma ivmesi.")]
    public float waterBuoyancyForce = 18f;
    [Tooltip("Suyun icindeki nesnelerin dogrusal hareketini yavaslatan akiskan direnci.")]
    public float waterLinearDrag = 3.2f;
    [Tooltip("Suyun icindeki nesnelerin donme hareketini yavaslatan acisal direnc.")]
    public float waterAngularDrag = 3f;
    [Tooltip("Su yuzeyine yakin nesnelerin dikey sekmesini sonumleyen yuzey gerilimi katsayisi.")]
    [Range(0f, 2f)]
    public float waterSurfaceTension = 0.75f;
    [Tooltip("Oyuncu suyun icindeyken yurume/yuzme hizi carpani.")]
    public float swimSpeedMultiplier = 0.62f;
    [Tooltip("Oyuncu suyun icinde Space tusuna bastiginda yukari cikma hizi.")]
    public float swimUpSpeed = 5f;
    [Tooltip("Suya dusen oyuncunun dusus hizinin suyun icinde korunan orani.")]
    [Range(0f, 1f)]
    public float swimPlungeRetention = 0.55f;
    [Tooltip("Suya dalis sirasinda ulasilabilecek maksimum asagi yonlu hiz (m/sn).")]
    public float swimMaxPlungeSpeed = 9f;
    [Tooltip("Oyuncu bosta dururken vucudunun ne kadarinin suyun altinda kalacagi (0-1).")]
    [Range(0.3f, 1f)]
    public float swimFloatImmersion = 0.8f;
    [Tooltip("Yuzeyden cikis atlayisinin normal ziplama hizina carpani.")]
    public float swimVaultMultiplier = 1.05f;
    [Tooltip("Yuzeyi yararken yukari hizi yavaslatan direnc katsayisi.")]
    public float swimBreachResistance = 5f;
}