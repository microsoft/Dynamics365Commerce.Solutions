# Efr setup guide

The sample registers Dynamics 365 Commerce transactions in the efsta EFR (Electronic Fiscal Register) through EFR's generic JSON interface. EFR signs the data, communicates with the tax authority, buffers offline registrations and keeps the fiscal journal.

## Prerequisites

- efsta EFR v2.5 or later with support for the country, in at least the version the efsta country guide requires, installed either on **each Store Commerce register** (Local EFR, default address `http://localhost:5618`) or on one server for several registers ([Multi POS](#one-efr-for-several-registers-multi-pos)). See the [efsta EFR documentation](https://docs.efsta.eu/efr/) for installation.
- For production: the registrations and certificates the country's fiscal law requires, as described in the efsta country guide.
- To build: the .NET SDK, the .NET Framework 4.8 targeting pack, and access to the Commerce NuGet feed (`nuget.config`).

## Build and install

```powershell
cd src\FiscalIntegration\Efr
dotnet build Efr.sln -c Release
```

| Output | Contents | Use |
|---|---|---|
| `ScaleUnit\bin\Release\netstandard2.0\CloudScaleUnitExtensionPackage.zip` | Commerce runtime extension | Cloud Scale Unit |
| `ScaleUnit.Installer\bin\Release\net48\Contoso.Efr.ScaleUnit.Installer.exe` | Commerce runtime extension | Self-hosted Commerce Scale Unit |
| `StoreCommerce.Installer\bin\Release\net48\Contoso.Efr.StoreCommerce.Installer.exe` | Commerce runtime and Hardware Station extensions | Store Commerce with a local Hardware Station |
| `HardwareStation.Installer\bin\Release\net48\Contoso.Efr.HardwareStation.Installer.exe` | Hardware Station extension | Shared Hardware Station on the EFR server (Multi POS, for example for Cloud POS) |

Run an installer with `install`, for example `Contoso.Efr.StoreCommerce.Installer.exe install`. The configuration XML files in `Configurations\` are not part of any package; import them in headquarters.

## EFR setup

### One EFR per register (Local EFR)

Install EFR on every register and configure its profile on EFR's control page (`http://localhost:5618/control`). Commerce does not send fiscal identifiers or certificates to EFR; they are configured only in EFR.

### One EFR for several registers (Multi POS)

Several registers can share one EFR. EFR then keeps a separate client per store and register, each with its own configuration, journal, counters, offline queue and fiscal number sequence. The connector needs no setting for this.

1. **Turn on `RN_TT` in the EFR profile before the first transaction.** If EFR has already registered a transaction in single-register mode, it answers `#RN_SINGLE`; follow efsta's procedure: delete the EFR folder, install a new EFR and configure it again (see the [efsta FAQ](https://docs.efsta.eu/faq/escalation-topics)). If that EFR has already registered fiscal transactions, make sure its journal is archived first (EFR Online mode, or contact efsta).
2. **Registers are created automatically at POS logon.** When a cashier logs on, the fiscal register initialization checks the register's EFR client. If it does not exist, it is created and its empty base data is filled from Commerce: the store number, name and primary address, and the register ID. Existing values are never overwritten. Each client counts as one POS license in the efsta portal.
3. **Verify each register's base data in EFR or the efsta portal,** and set the values the country requires. Until a required value is set, the logon reports a fiscal register error naming the register and the missing value.
4. **Choose the Hardware Station:**
   - *Shared Hardware Station on the EFR server* (Cloud POS, or registers without a local Hardware Station): install `Contoso.Efr.HardwareStation.Installer.exe` on that server and keep the endpoint address `http://localhost:5618`.
   - *Store Commerce registers with a local Hardware Station*: set the endpoint address to `http://{server}:5618` in the connector technical profile used by these registers.
5. **Network**: EFR is reached at `http://localhost:5618` or at the EFR's configured address and port, as efsta documents. EFR needs outbound HTTPS to efsta's hosts listed in the [efsta system requirements](https://docs.efsta.eu/efr/system-requirements/).
