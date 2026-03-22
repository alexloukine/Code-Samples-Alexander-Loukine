using Photon.Pun;
using UnityEngine;
using Input = InputWrapper; 

public class AvatarWeaponManager : MonoBehaviourPun
{
    [SerializeField] private Weapon _primaryWeapon;
    [SerializeField] private Weapon _secondaryWeapon;

    [SerializeField] private WeaponCollection weaponCollection;

    private void Start()
    {
        if (!photonView.IsMine)
        {
            enabled = false;
            return;
        }

        WeaponData primaryWeaponData = GetWeaponData("_pw");
        WeaponData secondaryWeaponData = GetWeaponData("_sw");

        _primaryWeapon.SetupWeapon(primaryWeaponData);
        _secondaryWeapon.SetupWeapon(secondaryWeaponData);

        UIManager.Instance.uiPrimaryWeaponImage.sprite = primaryWeaponData.weaponUIImage;
        UIManager.Instance.uiSecondaryWeaponImage.sprite = secondaryWeaponData.weaponUIImage;
    }

    private WeaponData GetWeaponData(string weaponSlotId)
    {
        WeaponData weaponSelection = null;
        object weaponSelectionIdObj;
        if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(weaponSlotId, out weaponSelectionIdObj))
        {
            string weaponId = (string)weaponSelectionIdObj;
            weaponSelection = weaponCollection.GetWeaponData(weaponId);
        }
        return weaponSelection;
    }
}
