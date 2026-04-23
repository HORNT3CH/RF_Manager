namespace RF_Manager.Models
{
    public class Enums
    {
        public enum RfUnitStatus
        {
            Active = 0,
            Storage = 1,
            OutForRepair = 2,
            OutOfService = 3
        }

        public enum EquipmentType
        {
            ClampTruck = 0,
            ForkLift = 1,
            SamplesCart = 2,
            RideOnForkLift = 3,
            ProductionStation = 4,
        }
    }
}
