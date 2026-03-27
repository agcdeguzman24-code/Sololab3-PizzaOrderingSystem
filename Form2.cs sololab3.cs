using MySql.Data.MySqlClient;
using Mysqlx.Crud;
using Org.BouncyCastle.Math;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZstdSharp.Unsafe;

namespace sololab3
{


    public partial class Form2 : Form
    {

        decimal totalRevenue = 0;
        int totalOrders = 0;

        bool ignoreLowStock = false;

        MySqlDataAdapter da;
        DataTable dt;
        DataTable dtOrders;

        int GetNextID()
        {
            int id = 1;

            var existingIDs = dt.AsEnumerable()
                .Select(row => Convert.ToInt32(row["id"]))
                .ToList();

            while (existingIDs.Contains(id))
            {
                id++;
            }

            return id;
        }

        void LoadInventory()
        {
            string connStr = "server=localhost;user id=root;password=;database=sololab3";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                string query = "SELECT * FROM inventory";
                da = new MySqlDataAdapter(query, conn);
                dt = new DataTable();
                da.Fill(dt);

                dataGridView1.DataSource = dt;
            }
        }

        void DeductIngredient(string ingredientName, int qtyUsed)
        {
            foreach (DataRow row in dt.Rows)
            {
                if (row["ingredient_name"].ToString() == ingredientName)
                {
                    int currentQty = Convert.ToInt32(row["quantity"]);
                    int newQty = currentQty - qtyUsed;

                    if (newQty < 0)
                    {
                        MessageBox.Show(ingredientName + " not enough stock!");
                        return;
                    }

                    row["quantity"] = newQty;
                }
            }
        }

        void CheckLowStock()
        {
            if (ignoreLowStock) return;

            listboxAlert.Items.Clear();

            foreach (DataRow row in dt.Rows)
            {
                int qty = row["quantity"] == DBNull.Value ? 0 : Convert.ToInt32(row["quantity"]);
                int reorder = row["reorder_level"] == DBNull.Value ? 0 : Convert.ToInt32(row["reorder_level"]);

                if (qty <= reorder)
                {
                    listboxAlert.Items.Add(row["ingredient_name"] + " LOW STOCK!");
                }
            }
        }

        void LoadSalesSummary()
        {
            string connStr = "server=localhost;user id=root;password=;database=sololab3";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                string query = "SELECT SUM(total_amount), COUNT(*) FROM sales";

                MySqlCommand cmd = new MySqlCommand(query, conn);
                MySqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    decimal totalRevenue = reader[0] != DBNull.Value ? Convert.ToDecimal(reader[0]) : 0;
                    int totalOrders = reader[1] != DBNull.Value ? Convert.ToInt32(reader[1]) : 0;

                    lblRevenue.Text = "Total Revenue: ₱" + totalRevenue;
                    lblOrders.Text = "Total Orders: " + totalOrders;
                }
            }
        }

        void LoadOrders(string searchID = "")
        {
            string connStr = "server=localhost;user id=root;password=;database=sololab3";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                string query = "SELECT * FROM Orders";

                if (!string.IsNullOrEmpty(searchID))
                {
                    query += " WHERE OrderID = @id";
                }

                MySqlDataAdapter daOrders = new MySqlDataAdapter(query, conn);

                if (!string.IsNullOrEmpty(searchID))
                {
                    daOrders.SelectCommand.Parameters.AddWithValue("@id", searchID);
                }

                dtOrders = new DataTable();
                daOrders.Fill(dtOrders);

                dataGridView2.DataSource = dtOrders;

                if (dataGridView2.Columns["OrderID"] != null)
                    dataGridView2.Columns["OrderID"].HeaderText = "Order ID";

                if (dataGridView2.Columns["OrderType"] != null)
                    dataGridView2.Columns["OrderType"].HeaderText = "Order Type";

                if (dataGridView2.Columns["Pizza"] != null)
                    dataGridView2.Columns["Pizza"].HeaderText = "Pizza";

                if (dataGridView2.Columns["PizzaSize"] != null)
                    dataGridView2.Columns["PizzaSize"].HeaderText = "Size";

                if (dataGridView2.Columns["PizzaQty"] != null)
                    dataGridView2.Columns["PizzaQty"].HeaderText = "Qty";

                if (dataGridView2.Columns["ExtraToppings"] != null)
                    dataGridView2.Columns["ExtraToppings"].HeaderText = "Toppings";

                if (dataGridView2.Columns["Beverages"] != null)
                    dataGridView2.Columns["Beverages"].HeaderText = "Drinks";

                if (dataGridView2.Columns["BeverageQty"] != null)
                    dataGridView2.Columns["BeverageQty"].HeaderText = "Drink Qty";

                if (dataGridView2.Columns["SideDish"] != null)
                    dataGridView2.Columns["SideDish"].HeaderText = "Side Dish";

                if (dataGridView2.Columns["SideQty"] != null)
                    dataGridView2.Columns["SideQty"].HeaderText = "Side Qty";

                if (dataGridView2.Columns["Total"] != null)
                    dataGridView2.Columns["Total"].HeaderText = "Total ₱";

                if (dataGridView2.Columns["TPayment"] != null)
                    dataGridView2.Columns["TPayment"].HeaderText = "Payment ₱";

                if (dataGridView2.Columns["PChange"] != null)
                    dataGridView2.Columns["PChange"].HeaderText = "Change ₱";

                dataGridView2.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                dataGridView2.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            }
        }
        

        void ClearControls(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is TextBox)
                {
                    c.Text = ""; 
                }

                if (c is CheckBox)
                {
                    ((CheckBox)c).Checked = false;
                }
                else if (c is NumericUpDown)
                {
                    ((NumericUpDown)c).Value = 0;
                }
                else if (c is ComboBox)
                {
                    ((ComboBox)c).SelectedIndex = -1;
                }

                if (c.HasChildren)
                {
                    ClearControls(c);
                }
            }
        }

        public string UserRole { get; set; }

        public Form2()
        {
            InitializeComponent();


        }

        void ComputeTotal()
        {
            decimal total = 0;

            // MEAT LOVERS
            if (meatlovers.Checked)
            {
                int qty = (int)nummeat.Value;
                string size = cmbsizemeat.Text;

                if (size == "Small") total += qty * 160;
                else if (size == "Medium") total += qty * 210;
                else if (size == "Large") total += qty * 260;
            }

            // CHEESE
            if (cheese.Checked)
            {
                int qty = (int)numchee.Value;
                string size = cmbsizechee.Text;

                if (size == "Small") total += qty * 140;
                else if (size == "Medium") total += qty * 190;
                else if (size == "Large") total += qty * 240;
            }

            // MUSHROOM
            if (mushroom.Checked)
            {
                int qty = (int)nummush.Value;
                string size = cmbsizemush.Text;

                if (size == "Small") total += qty * 150;
                else if (size == "Medium") total += qty * 200;
                else if (size == "Large") total += qty * 250;
            }

            // HAWAIIAN
            if (hawaiian.Checked)
            {
                int qty = (int)numhaw.Value;
                string size = cmbsizehaw.Text;

                if (size == "Small") total += qty * 155;
                else if (size == "Medium") total += qty * 205;
                else if (size == "Large") total += qty * 255;
            }

            // EXTRA TOPPINGS
            if (xchee.Checked)
            {
                total += 25;
            }

            if (xpep.Checked)
            {
                total += 25;
            }

            if (xmush.Checked)
            {
                total += 25;
            }

            if (xoliv.Checked)
            {
                total += 25;
            }

            if (xpine.Checked)
            {
                total += 25;
            }

            if (xonions.Checked)
            {
                total += 25;
            }

            if (xbell.Checked)
            {
                total += 25;
            }

            if (xbasils.Checked)
            {
                total += 25;
            }

            // DRINKS
            if (bevpep.Checked)
            {
                total += numpep.Value * 40;
            }

            if (bevpine.Checked)
            {
                total += numpine.Value * 30;
            }

            if (bevbeer.Checked)
            {
                total += numbeer.Value * 45;
            }

            if (bevcoc.Checked)
            {
                total += numcoc.Value * 40;
            }

            if (bevtea.Checked)
            {
                total += numtea.Value * 30;
            }

            // SIDES
            if (sidechick.Checked)
            {
                total += numchick.Value * 120;
            }

            if (sidefrie.Checked)
            {
                total += numfrie.Value * 60;
            }

            if (sidemozz.Checked)
            {
                total += nummozz.Value * 80;
            }

            if (sideonions.Checked)
            {
                total += numonions.Value * 55;
            }

            if (sidesalad.Checked)
            {
                total += numsalad.Value * 50;
            }


            lblTotal.Text = "TOTAL: ₱" + total;
        }
        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void Form2_Load(object sender, EventArgs e)
        {



            if (UserRole == "admin")
            {
                paneladmin.Visible = true;
                paneladmin.BringToFront();
            }
            else
            {
                paneladmin.Visible = false;
            }

            LoadInventory();
            CheckLowStock();
            LoadSalesSummary();


            dataGridView1.CellFormatting += dataGridView1_CellFormatting;

            dataGridView1.Columns["id"].HeaderText = "ID";
            dataGridView1.Columns["ingredient_name"].HeaderText = "Ingredient Name";
            dataGridView1.Columns["category"].HeaderText = "Category";
            dataGridView1.Columns["quantity"].HeaderText = "Quantity";
            dataGridView1.Columns["unit_price"].HeaderText = "Unit Price";
            dataGridView1.Columns["reorder_level"].HeaderText = "Re-Order Level";
            dataGridView1.Columns["supplier"].HeaderText = "Supplier";

            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dataGridView1.AllowUserToAddRows = false;

            cmbsizemeat.Items.Add("Small");
            cmbsizemeat.Items.Add("Medium");
            cmbsizemeat.Items.Add("Large");

            cmbsizechee.Items.Add("Small");
            cmbsizechee.Items.Add("Medium");
            cmbsizechee.Items.Add("Large");

            cmbsizemush.Items.Add("Small");
            cmbsizemush.Items.Add("Medium");
            cmbsizemush.Items.Add("Large");

            cmbsizehaw.Items.Add("Small");
            cmbsizehaw.Items.Add("Medium");
            cmbsizehaw.Items.Add("Large");

            viewcategory.Items.Add("ALL");
            viewcategory.Items.Add("CHEESE");
            viewcategory.Items.Add("DOUGH");
            viewcategory.Items.Add("SAUCE");
            viewcategory.Items.Add("TOPPINGS");
            viewcategory.Items.Add("BEVERAGES");
            viewcategory.Items.Add("SIDE DISH");

          
            dataGridView2.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dataGridView2.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dataGridView2.AllowUserToAddRows = false;
            dataGridView2.ReadOnly = true;

            dataGridView2.ColumnHeadersHeight = 40;
            dataGridView2.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;

            dataGridView2.DataSource = null;

        }
        private void panelstaff_Paint(object sender, PaintEventArgs e)
        {



        }

        private void btnlogout1_Click(object sender, EventArgs e)
        {
            Form1 f1 = new Form1();
            f1.Show();

            this.Close();
        }

        private void cheese_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void cmbsizechee_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numchee_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void meatlovers_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void cmbsizemeat_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void nummeat_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void mushroom_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void cmbsizemush_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void nummush_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void hawaiian_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void cmbsizehaw_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numhaw_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xchee_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xmush_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xpep_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xonions_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xbell_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xpine_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xbasils_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void xoliv_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void bevpep_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void bevcoc_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void bevtea_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void bevbeer_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void bevpine_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numpep_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numcoc_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numtea_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numbeer_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numpine_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void sidefrie_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void sideonions_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void sidechick_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void sidemozz_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void sidesalad_CheckedChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numfrie_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numonions_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numchick_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void nummozz_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void numsalad_ValueChanged(object sender, EventArgs e)
        {
            ComputeTotal();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // clear lahat EXCEPT cash/change
            ClearControls(this);

            lblTotal.Text = "TOTAL: ₱0";
            lblchange.Text = "CHANGE: ₱0";
            listboxOrder.Items.Clear();
        }

        private void btnplaceorder_Click(object sender, EventArgs e)
        {

            string formattedID = "";
            string pizzaList = "";
            string pizzasize = "";
            string toppingsList = "";
            string drinksList = "";
            string sidesList = "";
            int totalPizzaQty = 0;
            int totalDrinkQty = 0;
            int totalSideQty = 0;

            string orderType = "";

            if (rbdinein.Checked)
                orderType = "Dine-In";
            else if (rbtakeout.Checked)
                orderType = "Takeout";

            else
            {
                MessageBox.Show("Please select order type!");
                return;
            }


            // PIZZA

            string order = "--- CURRENT ORDER ---\n";
            order += "Order Type: " + orderType + "\n\n";
            decimal total = 0;

            if (meatlovers.Checked)
            {
                int qty = (int)nummeat.Value;
                totalPizzaQty += (int)nummeat.Value;

                string size = cmbsizemeat.Text;

                decimal price = 0;


                if (size == "Small")
                    price = qty * 160;
                else if (size == "Medium")
                    price = qty * 210;
                else if (size == "Large")
                    price = qty * 260;

                total += price;

                order += "Meat Lovers (" + size + ") x" + qty + "  ₱" + price + "\n";
                pizzaList += $"Meat Lovers, ";
                pizzasize += size + ", ";


                DeductIngredient("Dough", qty);
                DeductIngredient("Tomato Sauce", qty);
                DeductIngredient("Mozzarela Cheese", qty);
                DeductIngredient("Parmesan Cheese", qty);
                DeductIngredient("Ham", qty);
                DeductIngredient("Pepperoni", qty);
                DeductIngredient("Bacon Bits", qty);



            }

            if (mushroom.Checked)
            {
                int qty = (int)nummush.Value;
                totalPizzaQty += (int)nummush.Value;
                string size = cmbsizemush.Text;

                decimal price = 0;

                if (size == "Small")
                    price = qty * 150;
                else if (size == "Medium")
                    price = qty * 200;
                else if (size == "Large")
                    price = qty * 250;

                total += price;

                order += "Alfredo Mushroom (" + size + ") x" + qty + "  ₱" + price + "\n";
                pizzaList += $"Alfredo Mushroom, ";
                pizzasize += size + ", ";

                DeductIngredient("Dough", qty);
                DeductIngredient("Alfredo Sauce", qty);
                DeductIngredient("Mozzarela Cheese", qty);
                DeductIngredient("Parmesan Cheese", qty);
                DeductIngredient("Mushroom", qty);

                
            }

            if (cheese.Checked)
            {
                int qty = (int)numchee.Value;
                totalPizzaQty += (int)numchee.Value;
                string size = cmbsizechee.Text;

                decimal price = 0;

                if (size == "Small")
                    price = qty * 140;
                else if (size == "Medium")
                    price = qty * 190;
                else if (size == "Large")
                    price = qty * 240;

                total += price;

                order += "Cheesy Cheese (" + size + ") x" + qty + "  ₱" + price + "\n";
                pizzaList += $"Chessy Cheese, ";
                pizzasize += size + ", ";


                DeductIngredient("Dough", qty);
                DeductIngredient("Tomato Sauce", qty);
                DeductIngredient("Mozzarela Cheese", qty);
                DeductIngredient("Parmesan Cheese", qty);
            }

            if (hawaiian.Checked)
            {
                int qty = (int)numhaw.Value;
                totalPizzaQty += (int)numhaw.Value;
                string size = cmbsizehaw.Text;

                decimal price = 0;

                if (size == "Small")
                    price = qty * 155;
                else if (size == "Medium")
                    price = qty * 205;
                else if (size == "Large")
                    price = qty * 255;

                total += price;

                order += "Hawaiian (" + size + ") x" + qty + "  ₱" + price + "\n";
                pizzaList += $"Hawaiian, ";
                pizzasize += size + ", ";


                DeductIngredient("Dough", qty);
                DeductIngredient("Tomato Sauce", qty);
                DeductIngredient("Parmesan Cheese", qty);
                DeductIngredient("Mozzarela Cheese", qty);
                DeductIngredient("Ham", qty);
                DeductIngredient("Pineapple", qty);

            }

            //DRINKS

            if (bevbeer.Checked)
            {

                int softQty = (int)numbeer.Value;
                totalDrinkQty += (int)numbeer.Value;
                int softPrice = softQty * 45;
                total += softPrice;
                order += $"Root Beer x{softQty}  ₱{softPrice}\n";
                drinksList += $"Root Beer, ";

                DeductIngredient("Root Beer, ", softQty);

            }

            if (bevcoc.Checked)
            {
                int qty = (int)numcoc.Value;
                totalDrinkQty += (int)numcoc.Value;
                int subtotal = qty * 40;
                total += subtotal;
                order += $"Cocacola x{qty} ₱{subtotal}\n";
                drinksList += $"Cocacola, ";
                DeductIngredient("Cocacola", qty);

            }

            if (bevpep.Checked)
            {
                int qty = (int)numpep.Value;
                totalDrinkQty += (int)numpep.Value;
                int subtotal = qty * 40;
                total += subtotal;
                order += $"Dr. Pepper x{qty} ₱{subtotal}\n";
                drinksList += $"Dr. Pepper, ";
                DeductIngredient("Dr. Pepper", qty);
            }

            if (bevpine.Checked)
            {
                int qty = (int)numpine.Value;
                totalDrinkQty += (int)numpine.Value;
                int subtotal = qty * 30;
                total += subtotal;
                order += $"Pineapple Juice x{qty} ₱{subtotal}\n";
                drinksList += $"Pineapple Juice, ";

                DeductIngredient("Pineapple Juice", qty);
            }

            if (bevtea.Checked)
            {
                int qty = (int)numtea.Value;
                totalDrinkQty += (int)numtea.Value;
                int subtotal = qty * 30;
                total += subtotal;
                order += $"Iced Tea x{qty} ₱{subtotal}\n";
                drinksList += $"Iced Tea, ";

                DeductIngredient("Iced Tea", qty);
            }

            //SIDE DISHES

            if (sidechick.Checked)
            {
                int qty = (int)numchick.Value;
                totalSideQty += (int)numchick.Value;
                int subtotal = qty * 120;
                total += subtotal;
                order += $"Fried Chicken x{qty} ₱{subtotal}\n";
                sidesList += $"Fried Chicken, ";

                DeductIngredient("Fried Chicken", qty);
            }

            if (sidefrie.Checked)
            {
                int qty = (int)numfrie.Value;
                totalSideQty += (int)numfrie.Value;
                int subtotal = qty * 60;
                total += subtotal;
                order += $"French Fries x{qty} ₱{subtotal}\n";
                sidesList += $"French Fries, ";
                DeductIngredient("French Fries", qty);
            }

            if (sidemozz.Checked)
            {
                int qty = (int)nummozz.Value;
                totalSideQty += (int)nummozz.Value;
                int subtotal = qty * 80;
                total += subtotal;
                order += $"Mozzarella sticka x{qty} ₱{subtotal}\n";
                sidesList += $"Mozzarella Sticks, ";
                DeductIngredient("Mozzarella Sticks", qty);
            }

            if (sideonions.Checked)
            {
                int qty = (int)numonions.Value;
                totalSideQty += (int)numonions.Value;
                int subtotal = qty * 55;
                total += subtotal;
                order += $"Onion Rings x{qty} ₱{subtotal}\n";
                sidesList += $"Onion Rings, ";
                DeductIngredient("Onion Rings", qty);
            }

            if (sidesalad.Checked)
            {
                int qty = (int)numsalad.Value;
                totalSideQty += (int)numsalad.Value;
                int subtotal = qty * 50;
                total += subtotal;
                order += $"Ceasar Salad x{qty} ₱{subtotal}\n";
                sidesList += $"Ceasar Salad, ";
                DeductIngredient("Ceasar Salad", qty);
            }

            // EXTRA TOPPINGS

            if (xchee.Checked)
            {

                total += 25;
                order += "Extra Cheese " + "₱25\n";
                toppingsList += "Extra Cheese, ";
                DeductIngredient("Extra Cheese", 1);

            }


            if (xmush.Checked)
            {

                total += 25;
                order += "Extra Mushroom " + "₱25\n";
                toppingsList += "Extra Mushroom, ";
                DeductIngredient("Extra Mushroom", 1);


            }

            if (xpep.Checked)
            {

                total += 25;
                order += "Extra Pepperoni " + "₱25\n";
                toppingsList += "Extra Pepperoni, ";
                DeductIngredient("Extra Pepperoni", 1);


            }

            if (xbasils.Checked)
            {

                total += 25;
                order += "Basils  " + "25\n";
                toppingsList += "Basils, ";
                DeductIngredient("Basils", 1);

            }

            if (xpine.Checked)
            {

                total += 25;
                order += "Pineapple Tidbits " + "₱25\n";
                toppingsList += "Pineapple Tidbits, ";
                DeductIngredient("Pineapple Tidbits", 1);

            }

            if (xonions.Checked)
            {

                total += 25;
                order += "Onions " + "₱25\n";
                toppingsList += "Onions, ";
                DeductIngredient("Onions", 1);

            }

            if (xoliv.Checked)
            {

                total += 25;
                order += "Olives " + "₱25\n";
                toppingsList += "Olives, ";
                DeductIngredient("Olives", 1);

            }

            if (xbell.Checked)
            {

                total += 25;
                order += "Bell Pepper " + "₱25\n";
                toppingsList += "Bell Pepper, ";
                DeductIngredient("Bell Pepper", 1);

            }

            decimal cash = 0;
            decimal.TryParse(txtCash.Text, out cash);

            if (cash < total)
            {
                MessageBox.Show("Insufficient cash!");
                return;
            }

            decimal change = cash - total;

            order += "\n---------------------------\n";
            order += "TOTAL: ₱" + total + "\n";
            order += "PAYMENT: ₱" + cash + "\n";
            order += "CHANGE: ₱" + change + "\n";
            order += "THANK YOU!\n";

            totalRevenue += total;
            totalOrders++;
            
            lblRevenue.Text = "Revenue: ₱" + totalRevenue;
            lblOrders.Text = "Orders: " + totalOrders;

           

            string connStr = "server=localhost;user id=root;password=;database=sololab3";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                string orderQuery = @"INSERT INTO Orders 
(OrderType, Pizza, PizzaSize, PizzaQty, ExtraToppings, Beverages, BeverageQty, SideDish, SideQty, Total, TPayment, PChange) 
VALUES 
(@type, @pizza, @psize, @pqty, @toppings, @beverages, @bqty, @sidedish, @sqty, @total, @payment, @change)";

                MySqlCommand orderCmd = new MySqlCommand(orderQuery, conn);

                orderCmd.Parameters.AddWithValue("@type", orderType);
                orderCmd.Parameters.AddWithValue("@pizza", pizzaList);
                orderCmd.Parameters.AddWithValue("@psize", pizzasize);
                orderCmd.Parameters.AddWithValue("@pqty", totalPizzaQty);
                orderCmd.Parameters.AddWithValue("@toppings", toppingsList);
                orderCmd.Parameters.AddWithValue("@beverages", drinksList);
                orderCmd.Parameters.AddWithValue("@bqty", totalDrinkQty);
                orderCmd.Parameters.AddWithValue("@sidedish", sidesList);
                orderCmd.Parameters.AddWithValue("@sqty", totalSideQty);
                orderCmd.Parameters.AddWithValue("@total", total);
                orderCmd.Parameters.AddWithValue("@payment", cash);
                orderCmd.Parameters.AddWithValue("@change", change);

                orderCmd.ExecuteNonQuery();

                int orderID = (int)orderCmd.LastInsertedId;
                formattedID = orderID.ToString("D3");
                order = order.Replace("--- CURRENT ORDER ---\n",
                                      "--- CURRENT ORDER ---\nOrder ID: " + formattedID + "\n");



                string query = "INSERT INTO sales (total_amount, order_date) VALUES (@total, NOW())";

                MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@total", total);



                cmd.ExecuteNonQuery();
            }

            LoadSalesSummary();

            MessageBox.Show("Order placed successfully!");


            CheckLowStock();
            button2_Click(null, null);
            LoadInventory();
            LoadOrders(); 

            ignoreLowStock = false;

            listboxOrder.Items.Clear();

            foreach (string line in order.Split('\n'))
            {
                listboxOrder.Items.Add(line);
            }
        }

        private void paneladmin_Paint(object sender, PaintEventArgs e)
        {


        }

        private void btnnewing_Click(object sender, EventArgs e)
        {
            if (dt == null)
            {
                MessageBox.Show("Data not loaded!");
                return;
            }

            LoadInventory();

            int nextID = GetNextID();

            DataRow newRow = dt.NewRow();
            newRow["id"] = nextID;

            dt.Rows.Add(newRow);

            dataGridView1.ReadOnly = false;

            MessageBox.Show("New row added with ID: " + nextID.ToString("D3"));
        }

        private void btnedit_Click(object sender, EventArgs e)
        {
            dataGridView1.ReadOnly = false;
            dataGridView1.AllowUserToAddRows = false;


            foreach (DataGridViewColumn col in dataGridView1.Columns)
            {
                col.ReadOnly = false;
            }

            MessageBox.Show("Edit mode enabled.");
        }

        private void btnupdate_Click(object sender, EventArgs e)
        {
            dataGridView1.ReadOnly = false;

            foreach (DataGridViewColumn col in dataGridView1.Columns)
            {
                col.ReadOnly = true;
            }

            dataGridView1.Columns["quantity"].ReadOnly = false;

            MessageBox.Show("Update stock mode (Quantity only).");
        }

        private void btndel_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow != null)
            {
                dataGridView1.Rows.Remove(dataGridView1.CurrentRow);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {

            string connStr = "server=localhost;user id=root;password=;database=sololab3";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                string query = "SELECT * FROM inventory";
                MySqlDataAdapter newDa = new MySqlDataAdapter(query, conn);

                MySqlCommandBuilder cb = new MySqlCommandBuilder(newDa);

                newDa.InsertCommand = cb.GetInsertCommand();
                newDa.UpdateCommand = cb.GetUpdateCommand();
                newDa.DeleteCommand = cb.GetDeleteCommand();

                newDa.Update(dt);
            }

            MessageBox.Show("Saved to database!");
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dataGridView1.Columns[e.ColumnIndex].Name == "id")
            {
                if (e.Value != null && e.Value != DBNull.Value)
                {
                    int id;

                    if (int.TryParse(e.Value.ToString(), out id))
                    {
                        e.Value = id.ToString("D3");
                        e.FormattingApplied = true;
                    }
                }
            }
        }

        private void viewcategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            string selected = viewcategory.Text;

            if (selected == "ALL")
            {
                dataGridView1.DataSource = dt;
            }
            else
            {
                DataView dv = new DataView(dt);
                dv.RowFilter = $"category = '{selected}'";
                dataGridView1.DataSource = dv;
            }
        }

        private void btnlogoutadmin_Click(object sender, EventArgs e)
        {
            Form1 login = new Form1();
            login.Show();
            this.Close();
        }

        private void btndismiss_Click(object sender, EventArgs e)
        {
            ignoreLowStock = true;
            listboxAlert.Items.Clear();
        }

        private void btnrestock_Click_1(object sender, EventArgs e)
        {
            bool restocked = false;

            foreach (DataRow row in dt.Rows)
            {
                int qty = Convert.ToInt32(row["quantity"]);
                int reorder = Convert.ToInt32(row["reorder_level"]);

                if (qty <= reorder)
                {
                    row["quantity"] = qty + 10;
                    restocked = true;
                }
            }

            if (restocked)
            {
                MessageBox.Show("All low stock items restocked (+10)!");
            }
            else
            {
                MessageBox.Show("No low stock items.");
            }

            CheckLowStock();
        }

        private void txtid_TextChanged(object sender, EventArgs e)
        {
            if (dt == null) return;

            string search = txtid.Text.Trim();

            if (search == "")
            {
                dataGridView1.DataSource = dt;
                return;
            }

            int id;

            if (int.TryParse(search, out id))
            {
                string formattedID = id.ToString("D3");

                DataView dv = new DataView(dt);
                dv.RowFilter = $"Convert(id, 'System.String') LIKE '%{id}%'";
                dataGridView1.DataSource = dv;
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            decimal total = 0;
            decimal cash = 0;

            string totalText = lblTotal.Text.Replace("TOTAL: ₱", "");

            decimal.TryParse(totalText, out total);
            decimal.TryParse(txtCash.Text, out cash);

            decimal change = cash - total;

            if (cash < total)
            {
                lblchange.Text = "Change: ₱0";
            }
            else
            {
                lblchange.Text = "Change: ₱" + change;
            }
        }

        private void change_Click(object sender, EventArgs e)
        {

        }

        private void updateitem_Click(object sender, EventArgs e)
        {
            dataGridView2.Visible = true;
            panelupdate.Visible = true;

            dataGridView2.DataSource = null;
            searchid.Text = "";     
        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void searchid_TextChanged(object sender, EventArgs e)
        {

        }

        private void labelsearchid_Click(object sender, EventArgs e)
        {

        }

        private void btnsearch_Click(object sender, EventArgs e)
        {
            string id = searchid.Text.Trim();

            if (id == "")
            {
                MessageBox.Show("Enter Order ID!");
                return;
            }

            LoadOrders(id);
        }

        private void btnsaved_Click(object sender, EventArgs e)
        {
            string connStr = "server=localhost;user id=root;password=;database=sololab3";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                foreach (DataGridViewRow row in dataGridView2.Rows)
                {
                    if (row.IsNewRow) continue;

                    string query = @"UPDATE Orders SET 
                OrderType=@type,
                Pizza=@pizza,
                PizzaSize=@size,
                PizzaQty=@qty,
                ExtraToppings=@toppings,
                Beverages=@bev,
                SideDish=@side,
                Total=@total,
                TPayment=@payment,
                PChange=@change
                WHERE OrderID=@id";

                    MySqlCommand cmd = new MySqlCommand(query, conn);

                    cmd.Parameters.AddWithValue("@type", row.Cells["OrderType"].Value);
                    cmd.Parameters.AddWithValue("@pizza", row.Cells["Pizza"].Value);
                    cmd.Parameters.AddWithValue("@size", row.Cells["PizzaSize"].Value);
                    cmd.Parameters.AddWithValue("@qty", row.Cells["PizzaQty"].Value);
                    cmd.Parameters.AddWithValue("@toppings", row.Cells["ExtraToppings"].Value);
                    cmd.Parameters.AddWithValue("@bev", row.Cells["Beverages"].Value);
                    cmd.Parameters.AddWithValue("@side", row.Cells["SideDish"].Value);
                    cmd.Parameters.AddWithValue("@total", row.Cells["Total"].Value);
                    cmd.Parameters.AddWithValue("@payment", row.Cells["TPayment"].Value);
                    cmd.Parameters.AddWithValue("@change", row.Cells["PChange"].Value);
                    cmd.Parameters.AddWithValue("@id", row.Cells["OrderID"].Value);

                    cmd.ExecuteNonQuery();
                }

            }

            MessageBox.Show("Order updated successfully!");

            LoadOrders(); 
        }

        private void btnback_Click(object sender, EventArgs e)
        {
            panelupdate.Visible = false;
            dataGridView2.Visible = false;

            panelstaff.Visible = true;
            panelstaff.BringToFront();
        }

        private void panelupdate_Paint(object sender, PaintEventArgs e)
        {

        }

        private void editorder_Click(object sender, EventArgs e)
        {
            dataGridView2.ReadOnly = false;

            foreach (DataGridViewColumn col in dataGridView2.Columns)
            {
                if (col.Name == "OrderID")
                    col.ReadOnly = true; 
                else
                    col.ReadOnly = false;
            }

            MessageBox.Show("Edit mode ON!");
        }

        private void deleteorder_Click(object sender, EventArgs e)
        {
            if (dataGridView2.CurrentRow == null) return;

            int orderID = Convert.ToInt32(dataGridView2.CurrentRow.Cells["OrderID"].Value);

            string connStr = "server=localhost;user id=root;password=;database=sololab3";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                // DELETE SA ORDERS
                string q1 = "DELETE FROM Orders WHERE OrderID=@id";
                MySqlCommand cmd1 = new MySqlCommand(q1, conn);
                cmd1.Parameters.AddWithValue("@id", orderID);
                cmd1.ExecuteNonQuery();

                // DELETE SA SALES (kung may OrderID ka doon)
                string q2 = "DELETE FROM sales WHERE id=@id";
                MySqlCommand cmd2 = new MySqlCommand(q2, conn);
                cmd2.Parameters.AddWithValue("@id", orderID);
                cmd2.ExecuteNonQuery();
            }

            MessageBox.Show("Order deleted!");
            LoadOrders();
        }
    }
 }
