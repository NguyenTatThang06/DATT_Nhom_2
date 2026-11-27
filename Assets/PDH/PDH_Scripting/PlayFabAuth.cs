using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayFabAuth : MonoBehaviour
{
    [Header("REGISTER")]
    [SerializeField] private TMP_InputField registerEmailInput;
    [SerializeField] private TMP_InputField registerPasswordInput;
    [SerializeField] private TMP_InputField registerUsernameInput;
    
    [Header("LOGIN")]
    [SerializeField] private TMP_InputField loginEmailInput;
    [SerializeField] private TMP_InputField loginPasswordInput;
    [SerializeField] private Toggle autoLoginToggle;

    [Header("PANEL")]
    public GameObject registerPanel;
    public GameObject loginPanel;
    public GameObject optionPanel;
    public GameObject loginSuccessPanel;
    public GameObject settingPanel;
    
    [Header("BUTTON")]
    public GameObject exitBtn;
    public GameObject clickText;

    [Header("OTHER")]
    public TMP_Text registerStatusText;
    public TMP_Text loginStatusText;
    public TMP_Text welcomeText;

    private const string AutoLoginKey = "AutoLogin";
    private const string LoginEmailKey = "LoginEmail";
    private const string LoginPasswordKey = "LoginPassword";
    string currentRegisterUsername;
    string currentRegisterEmail;
    string currentLoginEmail;
    string currentRegisterPassword;
    string currentLoginPassword;

    
    void Start()
    {
        if (PlayerPrefs.GetInt(AutoLoginKey, 0) == 1)
        {
            AutoLogin();
        }
    }

    // cu phap gan ten panel trong OnClick: GameObject (tenpanelkhonghoa)Panel - Panel = tenpanelkhonghoa
    //vi du trong vscode GameObject loginPanel -> dat ten trong OnClick: login 

    private void AutoLogin()
    {
        currentLoginEmail = PlayerPrefs.GetString(LoginEmailKey, "");
        currentLoginPassword = PlayerPrefs.GetString(LoginPasswordKey, "");
        if(string.IsNullOrEmpty(currentLoginEmail) || string.IsNullOrEmpty(currentLoginPassword))
        {
            return;
        }

        

        LoginWithEmailAddressRequest request =
            new LoginWithEmailAddressRequest
            {
                Email = currentLoginEmail,
                Password = currentLoginPassword
            };

        PlayFabClientAPI.LoginWithEmailAddress(
            request,
            OnLoginSuccess,
            OnLoginError
        );
    }

    private void AddContactEmail()
    {
        AddOrUpdateContactEmailRequest request =
            new AddOrUpdateContactEmailRequest
            {
                EmailAddress = currentRegisterEmail
            };

        PlayFabClientAPI.AddOrUpdateContactEmail(
            request,
            result =>
            {
                Debug.Log("CONTACT EMAIL ADDED!");
                registerStatusText.text = "Please check your email to verify your account!";
            },
            error =>
            {
                Debug.LogError(error.GenerateErrorReport());
                registerStatusText.text = "Failed to send verification email!";
            }
        );
    }

    public void CheckEmailVerification()
    {
        //currentLoginEmail = loginEmailInput.text;

        PlayFabClientAPI.GetPlayerProfile(
            new GetPlayerProfileRequest
            {
                ProfileConstraints = new PlayerProfileViewConstraints
                {
                    ShowContactEmailAddresses = true
                }
            },
            result =>
            {
                if (result.PlayerProfile.ContactEmailAddresses != null)
                {
                    foreach (var email in result.PlayerProfile.ContactEmailAddresses)
                    {
                        if (email.EmailAddress.ToLower() == currentLoginEmail.ToLower())
                        {
                            if (email.VerificationStatus.ToString() == "Confirmed")
                            {
                                PlayerLogin();
                            }
                            else
                            {
                                loginStatusText.text = "Please verify your email first!";
                            }

                            return;
                        }
                    }
                }

                loginStatusText.text = "Please verify your email first!";
            },
            error =>
            {
                Debug.LogError(error.GenerateErrorReport());
            }
        );
    }

    public void ClickAnwh2Continue()
    {
        optionPanel.SetActive(true);
        clickText.SetActive(false);    
    }

    public void ToGame()
    {
        SceneManager.LoadScene("LoadingScene");
    }

    public void OpenPanel(string panelName)
    {
        if(panelName == "login")
        {
            optionPanel.SetActive(false);
            loginPanel.SetActive(true);
            exitBtn.SetActive(true);
        }
        if(panelName == "register")
        {
            optionPanel.SetActive(false);
            registerPanel.SetActive(true);
            exitBtn.SetActive(true);
        }
    }

    public void Exit()
    {
        loginPanel.SetActive(false);
        registerPanel.SetActive(false);
        optionPanel.SetActive(true);
        exitBtn.SetActive(false);
        loginSuccessPanel.SetActive(false);
    }

    public void Logoff()
    {
        loginPanel.SetActive(false);
        registerPanel.SetActive(false);
        optionPanel.SetActive(true);
        exitBtn.SetActive(false);
        loginSuccessPanel.SetActive(false);

        PlayerPrefs.SetInt(AutoLoginKey, 0);
        PlayerPrefs.DeleteKey(LoginEmailKey);
        PlayerPrefs.DeleteKey(LoginPasswordKey);
        PlayerPrefs.Save();
    }

    public void SettingOn()
    {
        loginSuccessPanel.SetActive(false);
        settingPanel.SetActive(true);
    }

    public void Back()
    {
        settingPanel.SetActive(false);
        loginSuccessPanel.SetActive(true);
    }

    public void PlayerRegister()
    {
        currentRegisterEmail = registerEmailInput.text;
        currentRegisterPassword = registerPasswordInput.text;
        currentRegisterUsername = registerUsernameInput.text;

        RegisterPlayFabUserRequest request =
            new RegisterPlayFabUserRequest
            {
                Username = currentRegisterUsername,
                Email = currentRegisterEmail,
                Password = currentRegisterPassword
                //RequireBothUsernameAndEmail = false
            };

        PlayFabClientAPI.RegisterPlayFabUser(
            request,
            OnRegisterSuccess,
            OnRegisterError
        );
    }


    public void PlayerLogin()
    {
        // Debug.Log(player1EmailInput);
        // Debug.Log(player1PasswordInput);
        
        currentLoginEmail =
            loginEmailInput.text;

        currentLoginPassword =
            loginPasswordInput.text;

        LoginWithEmailAddressRequest request =
            new LoginWithEmailAddressRequest
            {
                Email = currentLoginEmail,
                Password = currentLoginPassword
            };

        PlayFabClientAPI.LoginWithEmailAddress(
            request,
            OnLoginSuccess,
            OnLoginError
        );
    }

    private void OnLoginSuccess(LoginResult result)
    {
        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Gán danh tính trước khi các callback tải hồ sơ và Level có thể hoàn thành.
        string sessionPlayerId = result.PlayFabId;
        string sessionEmail = currentLoginEmail;
        PlayerDataManager.Instance?.SetPlayerInfo(sessionPlayerId, PlayerDataManager.Instance.PlayerID == sessionPlayerId
            ? PlayerDataManager.Instance.Username : null);
        
        // if(PlayerDataManager.Instance != null)
        // {
        //     PlayerDataManager.Instance.SetPlayerInfo(result.PlayFabId);
        // }
        // else
        // {
        //     Debug.LogError("Player Data not found!");
        // }


        PlayFabClientAPI.GetAccountInfo(
            new GetAccountInfoRequest(),

            result =>
            {
                // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
                // Bỏ callback cũ nếu phiên hoặc dữ liệu tài khoản đã thay đổi.
                if (PlayFabSettings.staticPlayer.PlayFabId != sessionPlayerId || result.AccountInfo.PlayFabId != sessionPlayerId) return;
                welcomeText.text = "WELCOME\n" + result.AccountInfo.Username;
                PlayerDataManager.Instance?.SetPlayerInfo(sessionPlayerId, result.AccountInfo.Username);
            },

            error =>
            {
                Debug.LogError(error.GenerateErrorReport());
            }
        );
        
        PlayFabClientAPI.GetPlayerProfile(
            new GetPlayerProfileRequest
            {
                ProfileConstraints = new PlayerProfileViewConstraints
                {
                    ShowContactEmailAddresses = true
                }
            },
            result =>
            {
                // [LEVEL SYSTEM - ADDED - 26/11/2026]
                // Chỉ chấp nhận kết quả xác minh của lần đăng nhập đang hoạt động.
                if (PlayFabSettings.staticPlayer.PlayFabId != sessionPlayerId || currentLoginEmail != sessionEmail) return;
                if (result.PlayerProfile.ContactEmailAddresses != null)
                {
                    foreach (var email in result.PlayerProfile.ContactEmailAddresses)
                    {
                        if (email.EmailAddress.ToLower() == currentLoginEmail.ToLower())
                        {
                            if (email.VerificationStatus.ToString() == "Confirmed")
                            {
                                // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
                                // Tải Level sau khi danh tính đã được gán.
                                PlayerDataManager.Instance?.LoadPlayerData();

                                // Dòng này t chèn vô (Thắng):
                                FarmDataManager.Instance.LoadFarmData();

                                if(autoLoginToggle.isOn)
                                {
                                    PlayerPrefs.SetInt(AutoLoginKey, 1);
                                    PlayerPrefs.SetString(LoginEmailKey, currentLoginEmail);
                                    PlayerPrefs.SetString(LoginPasswordKey, currentLoginPassword);
                                }
                                else
                                {
                                    PlayerPrefs.SetInt(AutoLoginKey, 0);
                                    PlayerPrefs.DeleteKey(LoginEmailKey);
                                    PlayerPrefs.DeleteKey(LoginPasswordKey);
                                }
                                PlayerPrefs.Save();

                                Debug.Log("LOGIN SUCCESS!");
                                // Debug.Log("PlayFab ID: " + result.PlayFabId);
                                loginStatusText.text = "Login Success!";

                                loginSuccessPanel.SetActive(true);
                                loginPanel.SetActive(false);
                                clickText.SetActive(false);
                                exitBtn.SetActive(true);
                            }
                            else
                            {
                                loginStatusText.text = "Please verify your email first!";
                                PlayerPrefs.SetInt(AutoLoginKey, 0);
                                PlayerPrefs.DeleteKey(LoginEmailKey);
                                PlayerPrefs.DeleteKey(LoginPasswordKey);
                            }

                            return;
                        }
                    }
                }

                loginStatusText.text = "Please verify your email first!";
            },
            error =>
            {
                Debug.LogError(error.GenerateErrorReport());
            }
        );
        // PlayFabClientAPI.GetAccountInfo(
        //     new GetAccountInfoRequest(),

        //     result =>
        //     {
        //         welcomeText.text = "WELCOME\n" + result.AccountInfo.Username;
        //     },

        //     error =>
        //     {
        //         Debug.LogError(error.GenerateErrorReport());
        //     }
        // );

        // if(autoLoginToggle.isOn)
        // {
        //     PlayerPrefs.SetInt(AutoLoginKey, 1);
        //     PlayerPrefs.SetString(LoginEmailKey, currentLoginEmail);
        //     PlayerPrefs.SetString(LoginPasswordKey, currentLoginPassword);
        // }
        // else
        // {
        //     PlayerPrefs.SetInt(AutoLoginKey, 0);
        //     PlayerPrefs.DeleteKey(LoginEmailKey);
        //     PlayerPrefs.DeleteKey(LoginPasswordKey);
        // }
        // PlayerPrefs.Save();

        // Debug.Log("LOGIN SUCCESS!");
        // Debug.Log("PlayFab ID: " + result.PlayFabId);
        // loginStatusText.text = "Login Success!";

        // loginSuccessPanel.SetActive(true);
        // loginPanel.SetActive(false);
        // clickText.SetActive(false);
        // exitBtn.SetActive(true);
    }

    void OnLoginError(PlayFabError error)
    {
        Debug.LogError("LOGIN FAILED!");
        Debug.LogError(
            error.GenerateErrorReport()
        );
        loginStatusText.text = "Login Failed!";

        PlayerPrefs.SetInt(AutoLoginKey, 0);
        PlayerPrefs.DeleteKey(LoginEmailKey);
        PlayerPrefs.DeleteKey(LoginPasswordKey);
        PlayerPrefs.Save();

        // loginStatusText.text =
        // error.ErrorMessage;
    }

    private void OnRegisterSuccess(RegisterPlayFabUserResult result)
    {
        Debug.Log("CREATE ACCOUNT SUCCESS!");
        Debug.Log("PlayFab ID: " + result.PlayFabId);
        registerStatusText.text = "Register Success!";

        AddContactEmail();
    }

    private void OnRegisterError(PlayFabError error)
    {
        Debug.LogError("CREATE ACCOUNT FAILED!");
        Debug.LogError(error.GenerateErrorReport());
        registerStatusText.text = "Register Failed!";
    }
}