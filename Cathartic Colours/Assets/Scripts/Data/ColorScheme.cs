namespace Data
{
    /// <summary>
    /// Which palette map the colour profile reads (CC-075): paint (red, yellow and blue mix to orange, purple and green)
    /// or light (red, green and blue mix to yellow, magenta and cyan). The setting decides how blocks are drawn; a save
    /// stores block colours by number, so it does not depend on the scheme.
    /// </summary>
    public enum ColorScheme
    {
        Paint = 0,
        Light = 1,
    }
}
