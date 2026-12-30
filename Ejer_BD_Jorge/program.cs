using System;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using MySql.Data.MySqlClient;

// aquí se define la cadena de conexión a la base de datos MySQL y la ruta del archivo CSV
string connectionString = "server=localhost;user=root;database=ESTUDIOSDESARROLLO;port=3306;password=;";
string rutaCsv = "indie_games_developers_limpio.csv";

// 'using' asegura que la conexión se cierre automáticamente al terminar el programa
using MySqlConnection connection = new MySqlConnection(connectionString);

try
{
    // Abrimos la conexión con el servidor MySQL
    connection.Open();
    Console.WriteLine("Conectado a ESTUDIOSDESARROLLO.");

    // Configuramos el lector de CSV tenga para separar por comas y respetar campos entrecomillados
    using TextFieldParser parser = new TextFieldParser(rutaCsv);
    parser.TextFieldType = FieldType.Delimited;
    parser.SetDelimiters(",");
    parser.HasFieldsEnclosedInQuotes = true;

    // Leemos y descartamos la primera fila (cabecera)
    if (!parser.EndOfData)
    {
        parser.ReadFields();
    }
    // Contadores para mostrar el resumen final por consola
    int estudiosInsertados = 0;
    int juegosInsertados = 0;


    // Recorremos el CSV fila a fila hasta llegar al final del archivo
    while (!parser.EndOfData)
    {
        string[] campos = parser.ReadFields();
        // Si la fila está vacía o no tiene las columnas mínimas necesarias, la saltamos
        if (campos == null || campos.Length < 5) continue;

        // Extraemos y limpiamos las columnas que sí nos interesan
        // Regex.Replace elimina las referencias tipo [1], [2] de el nombre del estudio
        string nombreEstudio = Regex.Replace(campos[0], @"\[\d+\]", "").Trim();
        string ciudad = campos[1].Trim();
        // campos[2] es Autonomous area -> se obvia
        string pais = campos[3].Trim();
        string juegosRaw = campos[4].Trim();
        // campos[5] es Notes -> se obvia

        // 1. Insertar estudio y obtener su ID autoincremental
        string queryEstudio = @"INSERT INTO ESTUDIO (nombre, ciudad, pais) 
                                VALUES (@Nombre, @Ciudad, @Pais);
                                SELECT LAST_INSERT_ID();";
        // Usamos parámetros (@Nombre, @Ciudad, @Pais) para evitar errores con comillas e inyección SQL
        // Si ciudad o país están vacíos, guardamos un NULL real en MySQL (DBNull.Value)
        using MySqlCommand cmdEstudio = new MySqlCommand(queryEstudio, connection);
        cmdEstudio.Parameters.AddWithValue("@Nombre", nombreEstudio);
        cmdEstudio.Parameters.AddWithValue("@Ciudad", string.IsNullOrEmpty(ciudad) ? DBNull.Value : ciudad);
        cmdEstudio.Parameters.AddWithValue("@Pais", string.IsNullOrEmpty(pais) ? DBNull.Value : pais);

        // ExecuteScalar devuelve el primer valor del SELECT LAST_INSERT_ID()
        int idEstudio = Convert.ToInt32(cmdEstudio.ExecuteScalar());
        estudiosInsertados++;

        // 2. Separamos los juegos por '|' e insertarmos en VIDEOJUEGO
        if (!string.IsNullOrEmpty(juegosRaw))
        {
            string[] listaJuegos = juegosRaw.Split('|', StringSplitOptions.RemoveEmptyEntries);

            foreach (string juego in listaJuegos)
            {
                string tituloLimpio = juego.Trim();
                if (string.IsNullOrEmpty(tituloLimpio)) continue;

                // Insertamos el videojuego vinculado al estudio mediante la clave foránea id_estudio (relación 1:N)
                // porque un estudio puede tener varios videojuegos, pero cada videojuego pertenece a un único estudio.
                string queryJuego = "INSERT INTO VIDEOJUEGO (titulo, id_estudio) VALUES (@Titulo, @IdEstudio)";
                using MySqlCommand cmdJuego = new MySqlCommand(queryJuego, connection);
                cmdJuego.Parameters.AddWithValue("@Titulo", tituloLimpio);
                cmdJuego.Parameters.AddWithValue("@IdEstudio", idEstudio);

                // ExecuteNonQuery ejecuta el INSERT sin esperar datos de vuelta
                cmdJuego.ExecuteNonQuery();
                juegosInsertados++;
            }
        }
    }
    // Mostramos el total de registros importados correctamente
    Console.WriteLine($"Importación completada: {estudiosInsertados} estudios y {juegosInsertados} videojuegos.");
}
catch (Exception ex)
{
    // Captura y muestra cualquier error de conexión, archivo o SQL
    Console.WriteLine("Error: " + ex.Message);
}