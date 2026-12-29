using Bindito.Core;
using ModSettings.Core;
using Timberborn.Modding;
using Timberborn.SettingsSystem;

namespace BeaverEngineering.Settings
{
    public sealed class SettingsConfigurator : Configurator
    {
        protected override void Configure() => Bind<EngineeringModSettings>().AsSingleton();
    }

    public sealed class EngineeringModSettings : ModSettingsOwner
    {
        public EngineeringModSettings(ISettings settings, ModSettingsOwnerRegistry registry, ModRepository repository)
            : base(settings, registry, repository)
        {
        }

        protected override string ModId => "LocalAI.BeaverEngineering";

        public override ModSettingsContext ChangeableOn => ModSettingsContext.All;

        public ModSetting<bool> NeedElectricians { get; } =
            new ModSetting<bool>(true, ModSettingDescriptor.CreateLocalized("BeaverEngineering.Setting.NeedElectricians"));

        public ModSetting<bool> SettlementLimit { get; } =
            new ModSetting<bool>(true, ModSettingDescriptor.CreateLocalized("BeaverEngineering.Setting.SettlementLimit"));

        public ModSetting<bool> NeedOperators { get; } =
            new ModSetting<bool>(true, ModSettingDescriptor.CreateLocalized("BeaverEngineering.Setting.NeedOperators"));

        public ModSetting<bool> BadwaterIllness { get; } =
            new ModSetting<bool>(true, ModSettingDescriptor.CreateLocalized("BeaverEngineering.Setting.BadwaterIllness"));

        protected override void OnAfterLoad()
        {
            NeedElectricians.ValueChanged += (_, _) => Apply();
            SettlementLimit.ValueChanged += (_, _) => Apply();
            NeedOperators.ValueChanged += (_, _) => Apply();
            BadwaterIllness.ValueChanged += (_, _) => Apply();
            Apply();
        }

        private void Apply() => EngineeringSettings.Set(NeedElectricians.Value, SettlementLimit.Value, NeedOperators.Value, BadwaterIllness.Value);
    }
}
