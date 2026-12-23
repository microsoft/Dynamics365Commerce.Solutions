# Overview

This folder contains the source code and configuration files of a sample that integrates Dynamics 365 Commerce with the [efsta](https://www.efsta.eu/) EFR (Electronic Fiscal Register) through EFR's generic JSON interface (EFR v2.5 or later). The sample extends the [fiscal integration functionality](https://learn.microsoft.com/dynamics365/commerce/localizations/fiscal-integration-for-retail-channel).

The first country is the Czech Republic (EET 2.0, from 1 January 2027). The solution has a country-agnostic core, data model and Hardware Station connector; country rules, including the base data each register needs before it can register, live in a country module, so other efsta countries can be added as country modules.

The sample runs side by side with the legacy [`EFRSample`](../EFRSample/README.md), which targets EFR's older XML interface and EET 1.0. `EFRSample` is unchanged.

# Getting started

See [SETUP.md](SETUP.md) for the prerequisites, building and installing the extensions, and the EFR setup.