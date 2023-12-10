using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using JetBrains.Annotations;
using Mono.Data.Sqlite;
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
            Debug.Log(crebas);

            IDbConnection con = instance.OpenConnection();
            instance.ExecuteQuery(con, crebas);
            instance.CloseConnection(con);

            DontDestroyOnLoad(gameObj);
        }
    }

    // TODO: think of a better solution for this mess
    private IDbConnection OpenConnection(string dbUri = "URI=file:koni.sqlite") {
        IDbConnection dbConnection = new SqliteConnection(dbUri);
        dbConnection.Open();
        return dbConnection;
    }

    private void CloseConnection(IDbConnection con) {
        con.Close();
    }

    private IDataReader ExecuteQuery(IDbConnection con, string query) {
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
        Debug.Log($"CreateUser({username}, {password})");
        bool creationSuccess = false;

        IDbConnection con = OpenConnection();

        try
        {    
            ExecuteQuery(con, $@"
                INSERT INTO user (username, password, privilege)
                VALUES ('{new SecureString(username)}', '{new SecureString(password)}', 2);
            ");
        } catch (SqliteException exp) {
            Debug.LogWarning(exp.Message);
        }

        CloseConnection(con);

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

        if(result.Read())
        {
            SecureString hashedPw = new SecureString(result.GetString(0), true);
            int privilege = result.GetInt16(1);
            loginSuccess = hashedPw.CheckString(password);
            if(loginSuccess)
            {
                currentUser = new User(username, password, privilege);
                FetchUserSurgeries();
            }
        } 

        if(loginSuccess)
        {
            Debug.Log($"Login of user {username} succeeded");
        } else {
            Debug.LogWarning($"Login of user {username} failed");
        }

        CloseConnection(con);
        return loginSuccess;
    }

    private List<Surgery> FetchSurgeries(string query, bool useDBname = false) {
        List<Surgery> surgeryList = new List<Surgery>();

        IDbConnection con = OpenConnection();
        IDataReader result = ExecuteQuery(con, query);

        while(result.Read()) {
            string name = useDBname
                ? result.GetString(4)
                : currentUser.Clearname;
            surgeryList.Add(
                new Surgery(result.GetInt16(0), name, false, result.GetFloat(1), result.GetInt16(2), result.GetFloat(3))
            );
        }

        CloseConnection(con);
        return surgeryList;
    }

    private bool FetchUserSurgeries() {
        bool fetchSuccessfull = false;

        if(currentUser != null) {
            List<Surgery> surgeries = FetchSurgeries($@"
                SELECT surgeryid, depth, lletz, volume
                FROM surgery
                WHERE surgery.username = '{currentUser.Username}';
            ");

            foreach (var s in surgeries)
            {
                CurrentUser.AddSurgery(s);
            }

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
        Debug.Log($"LogOutUser()");
        bool writeSuccess = false;

        if (currentUser != null && currentUser.Privileges != User.UserPrivileges.Guest)
        {
            //TODO: write all tagged values into the database (needsUpdate==true)
            // at the moment, we think that only new surgeries are written to DB
            string query = $@"INSERT INTO surgery (username, depth, lletz, contacttime, volume) VALUES ";
            query += string.Join(", ", currentUser.Surgeries.Where(x => x.NeedsUpdate).Select(x => x.ToSQLTuple()));
            query += ";";

            // Debug.Log(query);

            try
            {
                IDbConnection con = OpenConnection();
                ExecuteQuery(con, query);
                CloseConnection(con);
            }
            catch (SqliteException) {};
            
            currentUser = null;
            writeSuccess =  true;
        }
        return writeSuccess;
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
            List<User> userList = new ();

            IDbConnection con = OpenConnection();
            
            IDataReader result = ExecuteQuery(con, $@"
                SELECT username privilage
                FROM user;
            ");

            while(result.Read()) {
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
                SELECT surgeryid, depth, lletz, volume, username
                FROM surgery
                ORDER BY username;", true)
            : null;
    }

    /// <summary>
    /// <c>GetBestSurgeries</c> gets the Surgeries with the highest score from the DataBase.
    /// </summary>
    /// <param name="amount">Amount of Surgeries that should be exported</param>
    /// <returns>Returns List of Surgeries. If none is found, the returned List is empty.</returns>
    public List<Surgery> GetBestSurgeries(int amount)
    {
        //TODO: get the Surgeries with the best Score(??) from the DataBase. amount is used to limit the results.
        return FetchSurgeries($@"
            SELECT surgeryid, depth, lletz, volume
            FROM surgery
            WHERE surgery.username = '{currentUser.Username}';
            ORDER BY lletz DESC
            LIMIT {amount};
        ");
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
    public bool ExportAllStats(string path = "surgeries.csv")
    {
        if (currentUser?.Privileges == User.UserPrivileges.Admin)
        {
            //TODO: export all Surgeries as Excel
            
            Debug.Log($"ExportAllStats({path})");

            string[] emojiAnimal = {
                "🐉", "🐱", "🐳", "🦀", "🦖", "🦋", "🐛", "🐜",
                "🐝", "🐢", "🐶", "🦎", "🐍", "🦈", "🐚", "🦭",
                "🦜", "🐧", "🦉", "🐦", "🐙", "🐙", "🦗", "🐞",
            };

            string[] emojiPlant = {
                "🌸", "💮", "🪷", "🏵️", "🌵", "🪻", "🌺", "🏝️",
                "🗻", "🫛", "🍒", "🥥", "🥝", "🫐", "🍈", "🍍",
                "🍊", "🫑", "🌽", "🥕", "🍏", "🌶️", "🍇", "🥑",
            };

            List<Surgery> surgeries = GetAllSurgeries();
            System.Random random = new System.Random();
            List<int> choices = new ();
            Dictionary<string, string> nameMap = new Dictionary<string, string>();

            foreach(var n in surgeries.Select(x => x.Username).Distinct().ToList())
            {
                int animal, plant;
                do
                {
                    animal = random.Next(0, 24);
                    plant = random.Next(0, 24);
                } while (choices.Contains(animal + plant * 2));
                choices.Add(animal + plant * 2);
                
                nameMap.Add(n, emojiPlant[plant] + emojiAnimal[animal]);
            }


            string docPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            string data = "username, depth, lletz, contacttime, volume\n";
            data += string.Join("\n", surgeries.Select(x => x.ToCSV(nameMap[x.Username])));

            Debug.Log(data);

            using (StreamWriter outputFile = new StreamWriter(Path.Combine(docPath, path)))
            {
                outputFile.Write(data);
            }

            return true;
        }
        else
        {
            return false;
        }
    }
}
