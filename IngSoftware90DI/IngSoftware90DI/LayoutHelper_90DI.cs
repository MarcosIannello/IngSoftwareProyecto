namespace UI_90DI
{
    // Todas las pantallas se abren maximizadas con el contenido centrado. Los forms están
    // armados con posiciones fijas en el Designer, así que en vez de reacomodar cada control
    // se mete todo en un panel del tamaño justo y se centra ese panel; si la pantalla es más
    // chica que el contenido, aparecen scrollbars en vez de cortarse.
    public static class LayoutHelper_90DI
    {
        private const string NombrePanel = "pnlContenido_90DI";

        // Llamar en el Load de cada form (los controles ya están escalados al DPI del equipo).
        public static void AjustarAPantalla_90DI(Form form)
        {
            AsegurarEscaladoDpi(form);

            form.WindowState = FormWindowState.Maximized;
            form.AutoScroll = true;

            if (form.Controls[NombrePanel] is not Panel contenido)
            {
                // Lo acoplado (menú, imagen de fondo) ya ocupa la pantalla solo.
                var sueltos = form.Controls.Cast<Control>().Where(c => c.Dock == DockStyle.None).ToList();
                if (sueltos.Count == 0) return;

                contenido = EnvolverEnPanel(form, sueltos);
                form.Resize += (_, _) => Centrar(form, contenido);
            }

            Centrar(form, contenido);
        }

        // Para saber si un form entra completo (sin scroll) en una ventana de ese tamaño.
        public static bool EntraEn_90DI(Form form, Size ventana)
        {
            if (form.Controls[NombrePanel] is not Panel contenido) return true;

            int bordeAncho = form.Width - form.ClientSize.Width;
            int bordeAlto = form.Height - form.ClientSize.Height;
            return contenido.Width + bordeAncho <= ventana.Width
                && contenido.Height + bordeAlto <= ventana.Height;
        }

        // Un form sin AutoScaleMode no se escala: con 125% o 150% el texto crece pero los
        // controles no, y se corta. Se lo escala como si lo hubiera hecho el Designer a 96 DPI
        // con la fuente por defecto (Segoe UI 9).
        private static void AsegurarEscaladoDpi(Form form)
        {
            if (form.AutoScaleMode is not (AutoScaleMode.Inherit or AutoScaleMode.None)) return;

            form.AutoScaleMode = AutoScaleMode.Font;
            form.AutoScaleDimensions = new SizeF(7F, 15F);
            form.PerformAutoScale();
        }

        private static Panel EnvolverEnPanel(Form form, List<Control> controles)
        {
            int margen = form.LogicalToDeviceUnits(12);
            var limites = controles.Select(c => c.Bounds).Aggregate(Rectangle.Union);

            var contenido = new Panel
            {
                Name = NombrePanel,
                Size = new Size(limites.Width + 2 * margen, limites.Height + 2 * margen),
                TabIndex = 0
            };

            form.SuspendLayout();
            foreach (var c in controles)
            {
                c.Location = new Point(c.Left - limites.Left + margen, c.Top - limites.Top + margen);
                contenido.Controls.Add(c);
            }
            form.Controls.Add(contenido);
            form.ResumeLayout(true);

            return contenido;
        }

        private static void Centrar(Form form, Panel contenido)
        {
            var area = form.ClientSize;
            var scroll = form.AutoScrollPosition;
            contenido.Location = new Point(
                Math.Max(0, (area.Width - contenido.Width) / 2) + scroll.X,
                Math.Max(0, (area.Height - contenido.Height) / 2) + scroll.Y);
        }
    }
}
