namespace MHGenetics;
// The requested value is persisted in Options. The running activation is a
// snapshot taken at startup, never changed while a game is loaded.
public sealed class CatalogActivation {
 public bool Active {get;}
 public CatalogActivation(bool requested){Active=requested;}
 public bool RestartRequired(bool requested)=>Active!=requested;
}
