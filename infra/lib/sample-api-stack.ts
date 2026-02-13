import * as cdk from 'aws-cdk-lib';
import { Construct } from 'constructs';
import * as apigw from 'aws-cdk-lib/aws-apigateway';
import * as lambda from 'aws-cdk-lib/aws-lambda';

export class SampleApiStack extends cdk.Stack {
  constructor(scope: Construct, id: string, props?: cdk.StackProps) {
    super(scope, id, props);

    const dotnetFn = new lambda.Function(this, 'DotnetSampleFn', {
      runtime: lambda.Runtime.PROVIDED_AL2023,
      architecture: lambda.Architecture.ARM_64,
      handler: 'bootstrap',
      code: lambda.Code.fromAsset('../dotnet/publish'),
      memorySize: 512,
      timeout: cdk.Duration.seconds(10)
    });

    const javaFn = new lambda.Function(this, 'JavaSampleFn', {
      runtime: lambda.Runtime.PROVIDED_AL2023,
      architecture: lambda.Architecture.ARM_64,
      handler: 'bootstrap',
      code: lambda.Code.fromAsset('../java/publish'),
      memorySize: 512,
      timeout: cdk.Duration.seconds(10)
    });

    const api = new apigw.RestApi(this, 'SampleApi', { restApiName: 'sample-api' });
    const sample = api.root.addResource('sample');

    sample.addResource('dotnet').addMethod('POST', new apigw.LambdaIntegration(dotnetFn));
    sample.addResource('java').addMethod('POST', new apigw.LambdaIntegration(javaFn));
  }
}
