using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.WorkSystem;

namespace BeaverEngineering
{
    /// <summary>Each electrician with a job here supports a number of motor points, day and night, so that motors don't stop at the end of a shift.</summary>
    public sealed class ElectriciansHall : BaseComponent, IAwakableComponent, IFinishedStateListener, IMachine
    {
        private readonly MotorCrew _crew;
        private BeaverEngineeringElectriciansHallSpec _spec;
        private Workplace _workplace;

        public ElectriciansHall(MotorCrew crew) => _crew = crew;

        public int Electricians => _workplace.NumberOfAssignedWorkers;

        public int Points => Electricians * _spec.PointsPerElectrician + PointsFromExperience;

        /// <summary>Counted when a worker comes or goes, and each morning.</summary>
        public int PointsFromExperience => (int)((LibraryLink.WorthOf(_workplace) - Electricians) * _spec.PointsPerElectrician + .01f);

        /// <summary>The governor on the roof turns while it keeps a motor going.</summary>
        public float Pace => Electricians > 0 && _crew.Used > 0 ? 1 : 0;

        public int PointsPerElectrician => _spec.PointsPerElectrician;

        public void Awake()
        {
            _spec = GetComponent<BeaverEngineeringElectriciansHallSpec>();
            _workplace = GetComponent<Workplace>();
            DisableComponent();
        }

        public void OnEnterFinishedState()
        {
            EnableComponent();
            _workplace.WorkerAssigned += OnWorkersChanged;
            _workplace.WorkerUnassigned += OnWorkersChanged;
            _crew.Add(this);
        }

        public void OnExitFinishedState()
        {
            _workplace.WorkerAssigned -= OnWorkersChanged;
            _workplace.WorkerUnassigned -= OnWorkersChanged;
            _crew.Remove(this);
            DisableComponent();
        }

        private void OnWorkersChanged(object sender, WorkerChangedEventArgs e) => _crew.Changed();
    }
}
