using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using JetBrains.Annotations;
using Mono.Data.Sqlite;
using UnityEngine;
using UserData;
using UserData.Export;
using VR_Koni;
using VR_Koni.ElectroSnare;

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

            return instance;
        }
    }

    [CanBeNull] private User currentUser;

    public User CurrentUser
    {
        get => currentUser;
    }

    private float operationStartTime = 0f;
    private float operationEndTime = 0f;
    private float contactTime = 0f;
    private double volume = 0f;

    private const string db_backup_path = "_backup";

    public List<Tuple<float, float>> cuttingData = new();

    public delegate bool ExportDelegate(List<Surgery> surgeries, string filename);
    private ExportDelegate exportStrategy;

    public ExportDelegate ExportStrategy
    {
        set => exportStrategy = value;
    }

    /// <summary>
    /// Constructor <c>DataManager</c> of DataManager is private to disable instantiating.
    /// </summary>
    private DataManager()
    {
        exportStrategy = ExportExcel.Export;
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
            DontDestroyOnLoad(gameObject);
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

            string crebas = Resources.Load<TextAsset>("crebas.sql").text;
            // Debug.Log(crebas);

            IDbConnection con = instance.OpenConnection();
            instance.ExecuteQuery(con, crebas);
            instance.CloseConnection(con);

            DontDestroyOnLoad(gameObj);
            instance.SaveBackup();
        }
    }

    // TODO: think of a better solution for this mess
    private IDbConnection OpenConnection(string dbUri = "URI=file:koni.sqlite")
    {
        IDbConnection dbConnection = new SqliteConnection(dbUri);
        dbConnection.Open();
        return dbConnection;
    }

    private void CloseConnection(IDbConnection con)
    {
        con.Close();
    }

    private IDataReader ExecuteQuery(IDbConnection con, string query)
    {
        IDbCommand command = con.CreateCommand();
        command.CommandText = query;
        IDataReader dataReader = command.ExecuteReader();

        return dataReader;
    }

    /// <summary>
    /// <c>CreateUser</c> creates a new User into the DataBase.
    /// If the username is already in use, <c>CreateUser</c> returns false.
    /// </summary>
    /// <param name="username">Username of the new User</param>
    /// <param name="password">Password (not encrypted) of the new User</param>
    /// <returns>If a new User is created, true is returned. If the new User can't be created,
    /// either due to a DataBase failure or an invalid input, false is returned</returns>
    public bool CreateUser(string username, string password)
    {
        //TODO: check if username is valid and currently unused. If success write User in the DataBase and return User as Object
        bool creationSuccess = false;

        try
        {
            IDbConnection con = OpenConnection();

            ExecuteQuery(con, $@"
                INSERT INTO user (username, password, privilege)
                VALUES ('{new SecureString(username)}', '{new SecureString(password)}', {(int) User.UserPrivileges.Participant});
            ");

            CloseConnection(con);
            creationSuccess = true;

        }
        catch (SqliteException exp)
        {
            Debug.LogWarning(exp.Message);
        }

        Debug.Log($"User {username} has been created");

        return creationSuccess;
    }

    /// <summary>
    /// <c>LogInUser</c> fetches an existing User from the DataBase.
    /// If the username or the password aren't correct, <c>LogInUser</c> returns false.
    /// </summary>
    /// <param name="username">Username of the User</param>
    /// <param name="password">Password (not encrypted) of the User</param>
    /// <returns>If the username and password (encrypted) match to a DataBase entry, true is returned.
    /// If the User can't be retrieved from the DataBase, false is returned</returns>
    public bool LogInUser(string username, string password)
    {
        Debug.Log($"LogInUser({username}, {password})");

        currentUser = null;
        bool loginSuccess = false;

        IDbConnection con = OpenConnection();
        IDataReader result = ExecuteQuery(con, $@"
            SELECT password, privilege
            FROM user
            WHERE user.username = '{new SecureString(username)}';
        ");

        if (result.Read())
        {
            SecureString hashedPw = new SecureString(result.GetString(0), true);
            int privilege = result.GetInt16(1);
            loginSuccess = hashedPw.CheckString(password);
            if (loginSuccess)
            {
                currentUser = new User(username, password, privilege);
                FetchUserSurgeries();
            }
        }

        if (loginSuccess)
        {
            Debug.Log($"Login of user {username} succeeded");
        }
        else
        {
            Debug.LogWarning($"Login of user {username} failed");
        }

        CloseConnection(con);
        return loginSuccess;
    }

    private List<Surgery> FetchSurgeries(string query, bool useDBname = false)
    {
        List<Surgery> surgeryList = new List<Surgery>();

        IDbConnection con = OpenConnection();
        IDataReader result = ExecuteQuery(con, query);

        while (result.Read())
        {
            string name = useDBname
                ? result.GetString(0)
                : currentUser.Clearname;
            surgeryList.Add(
                new Surgery(name, result.GetFloat(1), result.GetInt16(2),
                    result.GetFloat(3), result.GetFloat(4), result.GetFloat(5),
                    DateTime.Parse(result.GetString(6)), result.GetInt16(7), result.GetInt16(8))
            );
        }

        CloseConnection(con);
        return surgeryList;
    }

    private bool FetchUserSurgeries()
    {
        bool fetchSuccessfull = false;

        if (currentUser != null)
        {
            List<Surgery> surgeries = FetchSurgeries($@"
                SELECT {Surgery.SQLHeader()}, surgeryid
                FROM surgery
                WHERE surgery.username = '{currentUser.Username}'
                ORDER BY operationdate ASC;
            ");

            CurrentUser.Surgeries.Clear();

            foreach (var s in surgeries)
            {
                CurrentUser.AddSurgery(s);
            }

            Debug.LogWarning($"Loaded {surgeries.Count} surgeries");
            fetchSuccessfull = true;
        }

        return fetchSuccessfull;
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
        if(currentUser.IsGuest())
            currentUser.Surgeries.Clear();
        currentUser = null;
    }

    /// <summary>
    /// <c>Shutdown</c> is used to gracefully shutdown the system.
    /// The data of the actual data is datad into the Database.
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
        bool writeSuccess = false;

        if (currentUser != null && currentUser.Privileges != User.UserPrivileges.Guest && currentUser.NeedSurgeryUpdate())
        {
            string query = $@"INSERT INTO surgery ({Surgery.SQLDepthHeader()}) VALUES ";
            query += string.Join(", ", currentUser.Surgeries.Where(x => x.NeedsUpdate).Select(x => x.ToSQLTuple()));
            query += ";";

            try
            {
                IDbConnection con = OpenConnection();
                ExecuteQuery(con, query);
                CloseConnection(con);
            }
            catch (SqliteException e)
            {
                Debug.LogError(e.Message);
            };

            writeSuccess = true;
        }
        return writeSuccess;
    }

    public string FetchCuttingData(int surgeryId)
    {
        IDbConnection con = OpenConnection();
        IDataReader result = ExecuteQuery(con, $@"
            SELECT depthdata
            FROM surgery
            WHERE surgery.surgeryid = {surgeryId};
        ");

        return result.Read() ? result.GetString(0) : "";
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
            List<User> userList = new();

            IDbConnection con = OpenConnection();

            IDataReader result = ExecuteQuery(con, $@"
                SELECT username privilage
                FROM user;
            ");

            while (result.Read())
            {
                userList.Append(
                    new User(result.GetString(0), "****", result.GetInt16(0))
                );
            }

            CloseConnection(con);

            return userList;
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
        return currentUser?.Privileges == User.UserPrivileges.Admin
            ? FetchSurgeries($@"
                SELECT {Surgery.SQLHeader()}, surgeryid
                FROM surgery
                ORDER BY username;", true)
            : null;
    }

    public List<int> GetLastLletz(int amount)
    {
        List<int> lletzList = new();
        
        IDbConnection con = OpenConnection();
        IDataReader result = ExecuteQuery(con,$@"
            SELECT lletz
            FROM surgery
            WHERE surgery.username = '{currentUser.Username}';
            ORDER BY surgery.operationdate DESC
            LIMIT {amount};
        ");

        while (result.Read())
            lletzList.Add(result.GetInt16(0));

        CloseConnection(con);
        return lletzList;
    }


    /// <summary>
    /// <c>ExportUserStats</c> exports stats (surgeries) that are stored in the DataBase and belong to a certain user
    /// into a file.
    /// </summary>
    /// <param name="user">User that surgeries should be exported</param>
    /// <param name="path">Path of the desired output-file</param>
    /// <returns>true if the export succeed, false if not</returns>
    public bool ExportUserStats(User user, string path)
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
    public bool ExportAllStats(string path = "surgeries")
    {
        if (currentUser?.Privileges == User.UserPrivileges.Admin)
        {
            List<Surgery> surgeries = GetAllSurgeries();

            //Export as Excel
            exportStrategy = ExportExcel.Export;
            exportStrategy(surgeries, path);

            //Export as .csv
            exportStrategy = ExportCSV.Export;
            exportStrategy(surgeries, path);

            Debug.Log($"ExportAllStats({path})");

            return true;
        }
        else
        {
            return false;
        }
    }

    public void OperationReset()
    {
        cuttingData.Clear();
        operationStartTime = 0f;
        operationEndTime = 0f;
        Timer.OnTimeChange -= ReceiveCuttingTime;
        ElectroSnareVR.onVolumeChange -= ReceiveVolume;
        GameManager.OnGameStateChanged -= UpdateGameState;
        ElectroSnareVR.onCuttingLengthChange -= ReceiveCuttingDepth;
    }

    public void OperationStart()
    {
        if (operationStartTime == 0f)
        {
            operationStartTime = Time.time;
            Debug.Log("Operation Start");
            Timer.OnTimeChange += ReceiveCuttingTime;
            ElectroSnareVR.onVolumeChange += ReceiveVolume;
            GameManager.OnGameStateChanged += UpdateGameState;
            ElectroSnareVR.onCuttingLengthChange += ReceiveCuttingDepth;
        }
    }
    private void UpdateGameState(GameState newState)
    {
        if (newState is GameState.Victory or GameState.Loose)
        {
            OperationEnd();
            GameManager.OnGameStateChanged -= UpdateGameState;
            GUIManager.Results.ShowStatisticsMenu();
        }
    }
    private void ReceiveCuttingTime(float cuttingTime)
    {
        contactTime = cuttingTime;
    }

    private void ReceiveVolume(double volume)
    {
        this.volume = volume;
    }

    private void ReceiveCuttingDepth(float depth)
    {
        if(depth != 0 || cuttingData.Any())
            cuttingData.Add(new Tuple<float, float>(Time.time, depth));
    }

    public void OperationEnd()
    {
        operationEndTime = Time.time;

        cuttingData.Insert(0, new Tuple<float, float>(0f, 0f));

    	Debug.Log("out of ram: " + string.Join("\n", cuttingData));

        float maxDepth = cuttingData.Max(x => x.Item2);

        Surgery s = new Surgery(
            currentUser,
            operationEndTime - operationStartTime,
            contactTime,
            maxDepth * 1000f,
            volume,
            cuttingData
        );

        currentUser.AddSurgery(s);
        if(!currentUser.IsGuest()) WriteCurrentUser();
        FetchUserSurgeries();

        Debug.Log("out of DB: " + string.Join("\n", currentUser.Surgeries.Last().FetchCuttingDataFromDB()));

        OperationReset();
    }

    public void SaveBackup()
    {
        Directory.CreateDirectory(db_backup_path);

        string target = @$"{db_backup_path}\{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.sqlite";

        File.Copy("koni.sqlite", target, true);
        List<string> files = GetBackupFiles();
        if(files.Count > 10)
        {
            files.Sort();
            File.Delete(files[0]);
        }
    }

    public bool LoadBackup(string filepath)
    {
        bool success;
        
        try
        {
            File.Copy(filepath, "koni.sqlite", true);
            success = true;
        }
        catch (System.Exception)
        {
            success = false;
        }
        
        return success;
    }

    public List<string> GetBackupFiles()
    {
        return Directory.GetFiles(db_backup_path).ToList();
    }
}
