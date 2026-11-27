using System.Drawing;
using System.Windows.Forms;

namespace Vista
{
    // formato comun para todas las grillas del programa
    public static class Grillas
    {
        // colores, fuente, seleccion por fila y solo lectura
        public static void Configurar(DataGridView grid)
        {
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.FromArgb(226, 232, 240);
            grid.BorderStyle = BorderStyle.None;
            grid.GridColor = Color.FromArgb(203, 213, 225);
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(15, 23, 42);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(15, 23, 42);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.RowTemplate.Height = AltoFila(grid);

            grid.DataBindingComplete += Grilla_DataBindingComplete;
        }

        // alto de las filas segun la fuente
        public static int AltoFila(DataGridView grid)
        {
            return grid.DefaultCellStyle.Font.Height + 12;
        }

        // cada vez que se cargan datos oculta los Id y arregla los titulos
        private static void Grilla_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            DataGridView grid = (DataGridView)sender;

            OcultarIds(grid);
            TitulosLegibles(grid);
        }

        // oculta las columnas que empiezan con Id_
        public static void OcultarIds(DataGridView grid)
        {
            foreach (DataGridViewColumn columna in grid.Columns)
            {
                if (columna.Name.StartsWith("Id_"))
                {
                    columna.Visible = false;
                }
            }
        }

        // cambia los guiones bajos por espacios en los titulos
        private static void TitulosLegibles(DataGridView grid)
        {
            foreach (DataGridViewColumn columna in grid.Columns)
            {
                if (columna.HeaderText != columna.Name)
                {
                    continue;
                }

                if (columna.Name == "NombreCategoria")
                {
                    columna.HeaderText = "Categoría";
                }
                else
                {
                    columna.HeaderText = columna.Name.Replace("_", " ");
                }
            }
        }
    }
}
