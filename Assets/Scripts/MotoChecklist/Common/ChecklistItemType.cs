namespace MotoChecklist
{
    // Itens fisicos interativos do checklist da moto.
    // Cada GameObject agarravel na cena referencia um destes pelo ObjectMenuController.
    //
    // Mapeamento item -> grupo logico (usado na pontuacao):
    //   Helmet       -> Helmet
    //   Headlight    -> Headlight
    //   Mirror       -> Mirrors        (1 ou mais retrovisores na cena; basta 1 ser pego)
    //   LicensePlate -> LicensePlate
    public enum ChecklistItemType
    {
        Helmet,
        Headlight,
        Mirror,
        LicensePlate
    }

    // Grupos logicos usados para pontuacao e para o painel de resultado.
    public enum ChecklistGroup
    {
        Helmet,
        Headlight,
        Mirrors,
        LicensePlate
    }
}
