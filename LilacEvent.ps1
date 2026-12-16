[CmdletBinding(DefaultParameterSetName='Signal')]
param(
    [Parameter(Mandatory,Position=0,ParameterSetName='Signal')]
    [ValidateSet('start','think','done','error','cancel','say','wave','heart')]
    [string]$Event,
    [Parameter(Mandatory,ParameterSetName='Run')][scriptblock]$Run,
    [ValidatePattern('^[a-zA-Z0-9_.:-]{1,64}$')][string]$Id='default',
    [Parameter(ParameterSetName='Signal')][ValidateLength(0,80)][string]$Text='',
    [switch]$TestPipe
)
function Send-LilacSignal([string]$Kind,[string]$Message) {
    $name=if($TestPipe){'LilacDragon.Test.1'}else{'LilacDragon.Events.1'}
    $client=[IO.Pipes.NamedPipeClientStream]::new('.', $name, [IO.Pipes.PipeDirection]::InOut,
        [IO.Pipes.PipeOptions]::Asynchronous,[Security.Principal.TokenImpersonationLevel]::Identification)
    try {
        $client.Connect(600)
        $data=[Text.Encoding]::UTF8.GetBytes("$Kind$([char]9)$Id$([char]9)$Message$([char]10)")
        $client.Write($data,0,$data.Length)
        $ack=[byte[]]::new(1)
        $read=$client.ReadAsync($ack,0,1)
        if(!$read.Wait(2000) -or $read.Result -ne 1 -or $ack[0] -ne 1){throw 'Signal rejected or timed out.'}
    } finally {$client.Dispose()}
}
if($PSCmdlet.ParameterSetName -eq 'Signal'){
    Send-LilacSignal $Event.ToLowerInvariant() $Text
    return
}
if(!$PSBoundParameters.ContainsKey('Id')){$Id=[guid]::NewGuid().ToString('N')}
try {Send-LilacSignal 'start' ''} catch {Write-Verbose $_.Exception.Message}
$end='error'
try {
    $global:LASTEXITCODE=0
    & $Run
    if($? -and $global:LASTEXITCODE -eq 0){$end='done'}
} finally {
    try {Send-LilacSignal $end ''} catch {Write-Verbose $_.Exception.Message}
}
