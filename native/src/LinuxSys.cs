using System;
using System.Collections.Generic;

namespace Yamato;

sealed class LinuxSys : Sys
{
    public override void Load(Data d) { }
    public override void Media(Data d) { }
    public override void Cmd(string c) { }
    public override void Seek(double s) { }
    public override List<Dev> Batteries() => new();
    protected override void Listen(Spectrum s) { }
}
