using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoboMate.Service
{
    class ArduinoService
    {
        private SerialPort port;

        public ArduinoService(string com)
        {
            port = new SerialPort(com, 9600);
            port.DataReceived += OnDataReceived;
        }

        public void Connect() => port.Open();

        public void Send(string msg) => port.WriteLine(msg);

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            string data = port.ReadLine();
        }
    }
}
