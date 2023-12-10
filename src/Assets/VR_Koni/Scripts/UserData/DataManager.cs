using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using UserData;

/// <summary>
/// Class <c>DataManager</c> acts as an interface between the backend (namespace UserData) and the ui-integration.
/// To ensure that there's only one instance in each scene of the application, it's implemented as singleton.
/// </summary>
public class DataManager : MonoBehaviour
{
    private static DataManager instance;
    public static DataManager Instance
    {
        get
        {
            if (instance == null)
            {
                SetupInstance();
            }
                
            Debug.Log("Instance requested");
    
            return instance;
        }
    }

    [CanBeNull] private User currentUser;

    public User CurrentUser
    {
        get => currentUser;
    }
    
    //TODO: DataBase
    //private DataBase dataBase;
    
    /// <summary>
    /// Constructor <c>DataManager</c> of DataManager is private to disable instantiating.
    /// </summary>
    private DataManager()
    {
        //TODO: DataBase
        //dataBase = new DataBase();
    }
    
    /// <summary>
    /// <c>Awake</c> ensures that there's only one instance of DataManager in the scene.
    /// DontDestroyOnLoad() ensures that the DataManager stays alive even when entering another scene.
    /// </summary>
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// <c>SetupInstance</c> Instantiate a new instance into the scene.
    /// </summary>
    private static void SetupInstance()
    {
        instance = FindObjectOfType<DataManager>();
        if (instance == null)
        {
            var gameObj = new GameObject();
            gameObj.name = "DataManager";
            instance = gameObj.AddComponent<DataManager>();
            DontDestroyOnLoad(gameObj);
        }
    }

    /// <summary>
    /// <c>CreateUser</c> creates a new User into the DataBase.
    /// If the username is already in use, <c>CreateUser</c> returns false.
    /// </summary>
    /// <param name="username">Username of the new User</param>
    /// <param name="password">Password (not encrypted) of the new User</param>
    /// <returns>If a new User is created, true is returned. If the new User can't be created,
    /// either due to a DataBase failure or an invalid input, false is returned</returns>
    public bool CreateUser(String username, String password)
    {
        //TODO: check if username is valid and currently unused. If success write User in the DataBase and return User as Object
        Debug.Log($"CreateUser({username}, {password})");

        currentUser = null;
        return false;
    }
    
    /// <summary>
    /// <c>LogInUser</c> fetches an existing User from the DataBase.
    /// If the username or the password aren't correct, <c>LogInUser</c> returns false.
    /// </summary>
    /// <param name="username">Username of the User</param>
    /// <param name="password">Password (not encrypted) of the User</param>
    /// <returns>If the username and password (encrypted) match to a DataBase entry, true is returned.
    /// If the User can't be retrieved from the DataBase, false is returned</returns>
    public bool LogInUser(String username, String password)
    {
        //TODO: check if username is in DataBase. If so, check that password is valid. If valid return User, if invalid return null
        Debug.Log($"LogInUser({username}, {password})");
        currentUser = null;
        return false;
    }
    
    /// <summary>
    /// <c>LogInGuest</c> enters the simulator with a guest-User.
    /// </summary>
    public void LogInGuest()
    {
        //TODO: check if username is in DataBase. If so, check that password is valid. If valid return User, if invalid return null
        Debug.Log($"LogInGuest()");
        currentUser = User.Guest();
    }

    /// <summary>
    /// <c>LogOutUser</c> logs out the currentUser and writes it's (new) data into the Database.
    /// The data that needs to be written is detected using the "needsUpdate"-flag.
    /// </summary>
    public void LogOutUser()
    {
        Debug.Log($"LogOutUser()");
        WriteCurrentUser();
        currentUser = null;
    }

    /// <summary>
    /// <c>Shutdown</c> is used to graceful shutdown the system.
    /// The data of the actual data is written into the Database.
    /// The data that needs to be written is detected using the "needsUpdate"-flag.
    /// </summary>
    public void Shutdown()
    {
        LogOutUser();
    }

    /// <summary>
    /// <c>WriteCurrentUser</c> writes all (new) data of the User into the DataBase. This includes all Surgeries a user did!
    /// The data that needs to be written is detected using the "needsUpdate"-flag.
    /// </summary>
    /// <returns>true if update succeed, false if not</returns>
    public bool WriteCurrentUser()
    {
        if (currentUser != null && currentUser.Privileges != User.UserPrivileges.Guest)
        {
            Debug.Log($"LogOutUser()");
            
            //TODO: write all tagged values into the database (needsUpdate==true)
            
            return false;
        }
        else
        {
            return false;
        }
    }

    /// <summary>
    /// <c>GetAllUsers</c> get all Users from the DataBase. This functionality is only available for Users with admin-privileges!
    /// </summary>
    /// <returns>Returns List of Users. If none is found, the returned List is empty.
    /// Calling the function without having admin-privileges returns null</returns> 
    [CanBeNull]
    public List<User> GetAllUsers()
    {
        if (currentUser?.Privileges == User.UserPrivileges.Admin)
        {
            Debug.Log($"GetAllUsers()");
            
            //TODO: get all Users from the DataBase
            
            return new List<User>();
        }
        else
        {
            return null;
        }
    }

    /// <summary>
    /// <c>GetAllSurgeries</c> get all Surgeries from the DataBase. This functionality is only available for Users with admin-privileges!
    /// </summary>
    /// <returns>Returns List of Surgeries. If none is found, the returned List is empty.
    /// Calling the function without having admin-privileges returns null</returns>
    [CanBeNull]
    public List<Surgery> GetAllSurgeries()
    {
        if (currentUser?.Privileges == User.UserPrivileges.Admin)
        {
            //TODO: get all Surgeries from the DataBase
            
            return new List<Surgery>();
        }
        else
        {
            return null;
        }
    }

    /// <summary>
    /// <c>GetBestSurgeries</c> gets the Surgeries with the highest score from the DataBase.
    /// </summary>
    /// <param name="amount">Amount of Surgeries that should be exported</param>
    /// <returns>Returns List of Surgeries. If none is found, the returned List is empty.</returns>
    public List<Surgery> GetBestSurgeries(int amount)
    {
        //TODO: get the Surgeries with the best Score(??) from the DataBase. amount is used to limit the results.
        return new List<Surgery>();
    }

    /// <summary>
    /// <c>ExportUserStats</c> exports stats (surgeries) that are stored in the DataBase and belong to a certain user
    /// into a file.
    /// </summary>
    /// <param name="user">User that surgeries should be exported</param>
    /// <param name="path">Path of the desired output-file</param>
    /// <returns>true if the export succeed, false if not</returns>
    public bool ExportUserStats(User user, String path)
    {
        //TODO: export all Surgeries as Excel
        Debug.Log($"ExportUserStats({user.Username}, {path})");
        return true;
    }
    
    /// <summary>
    /// <c>ExportAllStats</c> exports all stats (surgeries) that are stored in the DataBase into a file. This functionality is only available for Users with admin-privileges!
    /// </summary>
    /// <param name="path">Path of the desired output-file</param>
    /// <returns>true if the export succeed, false if not</returns>
    public bool ExportAllStats(String path)
    {
        if (currentUser?.Privileges == User.UserPrivileges.Admin)
        {
            //TODO: export all Surgeries as Excel
            
            Debug.Log($"ExportAllStats({path})");
            return true;
        }
        else
        {
            return false;
        }
    }
}
