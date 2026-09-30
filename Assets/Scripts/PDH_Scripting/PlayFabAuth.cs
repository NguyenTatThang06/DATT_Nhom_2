using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine.UI;

public class PlayFabAuth : MonoBehaviour
{
    [Header("REGISTER")]
    public TMP_InputField registerEmailInput;
    public TMP_InputField registerPasswordInput;
    
    [Header("LOGIN")]
    public TMP_InputField loginEmailInput;
    public TMP_InputField loginPasswordInput;

    [Header("PANEL")]
    public GameObject registerPanel;
    public GameObject loginPanel;
    public GameObject optionPanel;
    
    [Header("BUTTON")]
    public GameObject exitBtn;

    [Header("OTHER")]
    string currentRegisterEmail;
    string currentLoginEmail;
    string currentRegisterPassword;
    string currentLoginPassword;

    
    // void Start()
    // {
    //     var request = new LoginWithCustomIDRequest
    //     {
    //         CustomId = SystemInfo.deviceUniqueIdentifier,
    //         CreateAccount = true
    //     };

    //     PlayFabClientAPI.LoginWithCustomID(
    //         request,
    //         result =>
    //         {
    //             Debug.Log("PLAYFAB LOGIN SUCCESS!");
    //             Debug.Log("PlayFab ID: " + result.PlayFabId);
    //         },
    //         error =>
    //         {
    //             Debug.LogError("PLAYFAB LOGIN FAILED!");
    //             Debug.LogError(error.GenerateErrorReport());
    //         }
    //     );
    // }

    // cu phap gan ten panel trong OnClick: GameObject (tenpanelkhonghoa)Panel - Panel = tenpanelkhonghoa
    //vi du trong vscode GameObject loginPanel -> dat ten trong OnClick: login 

    

    public void ClickAnwh2Continue()
    {
        optionPanel.SetActive(true);    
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
    }

    public void PlayerRegister()
    {
        currentRegisterEmail = registerEmailInput.text;
        currentRegisterPassword = registerPasswordInput.text;

        RegisterPlayFabUserRequest request =
            new RegisterPlayFabUserRequest
            {
                Email = currentRegisterEmail,
                Password = currentRegisterPassword,
                RequireBothUsernameAndEmail = false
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
        Debug.Log("LOGIN SUCCESS!");
        Debug.Log("PlayFab ID: " + result.PlayFabId);

        
    }

    void OnLoginError(PlayFabError error)
    {
        Debug.LogError("LOGIN FAILED!");
        Debug.LogError(
            error.GenerateErrorReport()
        );

        // loginStatusText.text =
        // error.ErrorMessage;
    }

    private void OnRegisterSuccess(RegisterPlayFabUserResult result)
    {
        Debug.Log("CREATE ACCOUNT SUCCESS!");
        Debug.Log("PlayFab ID: " + result.PlayFabId);
    }

    private void OnRegisterError(PlayFabError error)
    {
        Debug.LogError("CREATE ACCOUNT FAILED!");
        Debug.LogError(error.GenerateErrorReport());
    }
}